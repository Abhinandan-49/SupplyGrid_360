using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SupplyGrid360.Api.ExceptionHandling;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;
using SupplyGrid360.UnitTests.TestHelpers;
using Xunit;

namespace SupplyGrid360.UnitTests;

public class StockConcurrencyTests
{
    [Fact]
    public async Task AdjustStockAsync_WhenDbUpdateConcurrencyExceptionOccurs_PropagatesAndSkipsCacheInvalidation()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var cacheMock = new Mock<IStockCacheService>();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = "WH-TEST-01",
            Name = "Test Hub",
            Location = "Newark, NJ",
            IsActive = true
        };
        var product = new Product
        {
            Id = Guid.NewGuid(),
            SKU = "SKU-CONC-01",
            Name = "Concurrency Widget",
            Description = "Test",
            Category = "Hardware",
            UnitPrice = 10m,
            ReorderThreshold = 5,
            ReorderQuantity = 20
        };
        var item = new InventoryItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = product.Id,
            QuantityOnHand = 50,
            ReservedQuantity = 10,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };

        db.Warehouses.Add(warehouse);
        db.Products.Add(product);
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        db.ThrowConcurrencyOnSave = true;

        var service = new InventoryService(db, cacheMock.Object, clock);
        var request = new AdjustStockRequest(
            WarehouseId: warehouse.Id,
            SKU: "SKU-CONC-01",
            Type: StockTransactionType.Outbound,
            QuantityDelta: 5,
            ReferenceCode: "ORD-1001",
            Notes: "Concurrent pick",
            RowVersion: Convert.ToBase64String(item.RowVersion));

        // Act
        var act = () => service.AdjustStockAsync(request);

        // Assert
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
        cacheMock.Verify(
            c => c.InvalidateStockAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AdjustStockAsync_OutboundExceedingAvailableAfterReservations_ThrowsInsufficientStockException()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var cacheMock = new Mock<IStockCacheService>();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-01", Name = "W1", Location = "NY", IsActive = true };
        var product = new Product { Id = Guid.NewGuid(), SKU = "SKU-RES-01", Name = "Reserved Item", Description = "D", Category = "C", UnitPrice = 20m, ReorderThreshold = 5, ReorderQuantity = 10 };
        var item = new InventoryItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = product.Id,
            QuantityOnHand = 20,
            ReservedQuantity = 15, // Available = 5
            RowVersion = [1, 2, 3, 4]
        };

        db.Warehouses.Add(warehouse);
        db.Products.Add(product);
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var service = new InventoryService(db, cacheMock.Object, clock);
        var request = new AdjustStockRequest(
            WarehouseId: warehouse.Id,
            SKU: "SKU-RES-01",
            Type: StockTransactionType.Outbound,
            QuantityDelta: 6, // Exceeds available (5)
            ReferenceCode: "SHIP-900");

        // Act
        var act = () => service.AdjustStockAsync(request);

        // Assert
        var ex = await act.Should().ThrowAsync<InsufficientStockException>();
        ex.Which.AvailableQuantity.Should().Be(5);
        ex.Which.RequestedQuantity.Should().Be(6);
    }

    [Fact]
    public async Task AdjustStockAsync_ValidOutbound_DecrementsOnHandRecordsTransactionAndInvalidatesCache()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var cacheMock = new Mock<IStockCacheService>();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-01", Name = "W1", Location = "NY", IsActive = true };
        var product = new Product { Id = Guid.NewGuid(), SKU = "SKU-OUT-01", Name = "Outbound Item", Description = "D", Category = "C", UnitPrice = 20m, ReorderThreshold = 5, ReorderQuantity = 10 };
        var item = new InventoryItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = product.Id,
            QuantityOnHand = 20,
            ReservedQuantity = 5, // Available = 15
            RowVersion = [1, 2, 3, 4]
        };

        db.Warehouses.Add(warehouse);
        db.Products.Add(product);
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var service = new InventoryService(db, cacheMock.Object, clock);
        var request = new AdjustStockRequest(
            WarehouseId: warehouse.Id,
            SKU: "sku-out-01",
            Type: StockTransactionType.Outbound,
            QuantityDelta: 10,
            ReferenceCode: "SHIP-200");

        // Act
        var result = await service.AdjustStockAsync(request);

        // Assert
        result.QuantityOnHand.Should().Be(10);
        result.ReservedQuantity.Should().Be(5);
        result.AvailableQuantity.Should().Be(5);

        var tx = await db.StockTransactions.SingleAsync();
        tx.Type.Should().Be(StockTransactionType.Outbound);
        tx.QuantityDelta.Should().Be(-10);
        tx.ReferenceCode.Should().Be("SHIP-200");

        cacheMock.Verify(
            c => c.InvalidateStockAsync(warehouse.Id, "SKU-OUT-01", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GlobalExceptionHandler_OnDbUpdateConcurrencyException_Returns409ConflictProblemDetails()
    {
        // Arrange
        var envMock = new Mock<IHostEnvironment>();
        envMock.Setup(e => e.EnvironmentName).Returns("Production");

        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance, envMock.Object);
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/inventory/adjust";
        context.Response.Body = new MemoryStream();

        var exception = new DbUpdateConcurrencyException("Concurrency violation");

        // Act
        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);

        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(context.Response.Body);
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Title.Should().Be("Concurrency Conflict");
    }
}
