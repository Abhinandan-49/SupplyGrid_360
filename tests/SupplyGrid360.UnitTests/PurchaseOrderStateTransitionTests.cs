using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Domain.Exceptions;
using SupplyGrid360.Domain.Rules;
using SupplyGrid360.UnitTests.TestHelpers;
using Xunit;

namespace SupplyGrid360.UnitTests;

public class PurchaseOrderStateTransitionTests
{
    [Theory]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Submitted, true)]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Cancelled, true)]
    [InlineData(PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Dispatched, true)]
    [InlineData(PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Cancelled, true)]
    [InlineData(PurchaseOrderStatus.Dispatched, PurchaseOrderStatus.Received, true)]
    [InlineData(PurchaseOrderStatus.Dispatched, PurchaseOrderStatus.Cancelled, true)]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Dispatched, false)]
    [InlineData(PurchaseOrderStatus.Draft, PurchaseOrderStatus.Received, false)]
    [InlineData(PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Received, false)]
    [InlineData(PurchaseOrderStatus.Submitted, PurchaseOrderStatus.Draft, false)]
    [InlineData(PurchaseOrderStatus.Dispatched, PurchaseOrderStatus.Submitted, false)]
    [InlineData(PurchaseOrderStatus.Received, PurchaseOrderStatus.Cancelled, false)]
    [InlineData(PurchaseOrderStatus.Received, PurchaseOrderStatus.Dispatched, false)]
    [InlineData(PurchaseOrderStatus.Cancelled, PurchaseOrderStatus.Draft, false)]
    [InlineData(PurchaseOrderStatus.Cancelled, PurchaseOrderStatus.Submitted, false)]
    public void PurchaseOrderStateMachine_EnforcesValidTransitions(
        PurchaseOrderStatus current,
        PurchaseOrderStatus next,
        bool expectedAllowed)
    {
        PurchaseOrderStateMachine.CanTransition(current, next).Should().Be(expectedAllowed);

        var act = () => PurchaseOrderStateMachine.EnsureCanTransition(current, next);
        if (expectedAllowed)
        {
            act.Should().NotThrow();
        }
        else
        {
            act.Should().Throw<InvalidStateTransitionException>();
        }
    }

    [Fact]
    public async Task UpdateStatusAsync_WhenTransitionedToReceived_IncrementsStockRecordsTransactionsResolvesAlertsAndInvalidatesCache()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var cacheMock = new Mock<IStockCacheService>();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-EAST-01", Name = "East", Location = "NJ", IsActive = true };
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "Apex", ContactEmail = "apex@example.com", LeadTimeDays = 4, IsActive = true };
        var prodExisting = new Product { Id = Guid.NewGuid(), SKU = "SKU-001", Name = "Existing", Description = "D", Category = "C", UnitPrice = 10m, ReorderThreshold = 10, ReorderQuantity = 25 };
        var prodNew = new Product { Id = Guid.NewGuid(), SKU = "SKU-002", Name = "New Stock", Description = "D", Category = "C", UnitPrice = 20m, ReorderThreshold = 5, ReorderQuantity = 15 };

        var existingItem = new InventoryItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = prodExisting.Id,
            QuantityOnHand = 4,
            ReservedQuantity = 1,
            RowVersion = [1, 0, 0, 0]
        };

        var openAlert = new ReorderAlert
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = prodExisting.Id,
            CurrentAvailableStock = 3,
            Threshold = 10,
            Status = ReorderAlertStatus.Open,
            CreatedAtUtc = clock.UtcNow.AddHours(-2)
        };

        var poId = Guid.NewGuid();
        var po = new PurchaseOrder
        {
            Id = poId,
            OrderNumber = "PO-20261215-001",
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            Status = PurchaseOrderStatus.Dispatched,
            CreatedAtUtc = clock.UtcNow.AddDays(-2),
            ExpectedDeliveryUtc = clock.UtcNow,
            Lines =
            [
                new PurchaseOrderLine { Id = Guid.NewGuid(), PurchaseOrderId = poId, ProductId = prodExisting.Id, QuantityOrdered = 25, UnitCost = 8.50m },
                new PurchaseOrderLine { Id = Guid.NewGuid(), PurchaseOrderId = poId, ProductId = prodNew.Id, QuantityOrdered = 15, UnitCost = 17.00m }
            ]
        };

        db.Warehouses.Add(warehouse);
        db.Suppliers.Add(supplier);
        db.Products.AddRange(prodExisting, prodNew);
        db.InventoryItems.Add(existingItem);
        db.ReorderAlerts.Add(openAlert);
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();

        var service = new PurchaseOrderService(db, cacheMock.Object, clock);

        // Act
        var result = await service.UpdateStatusAsync(po.Id, new UpdatePurchaseOrderStatusRequest(PurchaseOrderStatus.Received));

        // Assert
        result.Status.Should().Be(PurchaseOrderStatus.Received);
        result.ReceivedAtUtc.Should().Be(clock.UtcNow);

        var updatedExisting = await db.InventoryItems.SingleAsync(i => i.ProductId == prodExisting.Id);
        updatedExisting.QuantityOnHand.Should().Be(29); // 4 + 25

        var createdNew = await db.InventoryItems.SingleAsync(i => i.ProductId == prodNew.Id);
        createdNew.QuantityOnHand.Should().Be(15);

        var transactions = await db.StockTransactions.ToListAsync();
        transactions.Should().HaveCount(2);
        transactions.Should().OnlyContain(t => t.Type == StockTransactionType.Inbound && t.ReferenceCode == "PO-20261215-001");

        var resolvedAlert = await db.ReorderAlerts.SingleAsync(a => a.Id == openAlert.Id);
        resolvedAlert.Status.Should().Be(ReorderAlertStatus.Resolved);

        cacheMock.Verify(c => c.InvalidateStockAsync(warehouse.Id, "SKU-001", It.IsAny<CancellationToken>()), Times.Once);
        cacheMock.Verify(c => c.InvalidateStockAsync(warehouse.Id, "SKU-002", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_InvalidTransition_ThrowsInvalidStateTransitionException()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var cacheMock = new Mock<IStockCacheService>();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-01", Name = "W", Location = "NY", IsActive = true };
        var supplier = new Supplier { Id = Guid.NewGuid(), Name = "S", ContactEmail = "s@example.com", LeadTimeDays = 3, IsActive = true };
        var po = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = "PO-DRAFT-1",
            SupplierId = supplier.Id,
            WarehouseId = warehouse.Id,
            Status = PurchaseOrderStatus.Draft,
            CreatedAtUtc = clock.UtcNow
        };

        db.Warehouses.Add(warehouse);
        db.Suppliers.Add(supplier);
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();

        var service = new PurchaseOrderService(db, cacheMock.Object, clock);

        // Act
        var act = () => service.UpdateStatusAsync(po.Id, new UpdatePurchaseOrderStatusRequest(PurchaseOrderStatus.Received));

        // Assert
        await act.Should().ThrowAsync<InvalidStateTransitionException>();
    }
}
