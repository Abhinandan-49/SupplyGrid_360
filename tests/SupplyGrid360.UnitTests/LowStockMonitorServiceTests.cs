using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.UnitTests.TestHelpers;
using Xunit;

namespace SupplyGrid360.UnitTests;

public class LowStockMonitorServiceTests
{
    [Fact]
    public async Task ScanAndCreateAlertsAsync_CreatesAlertOnlyOncePerActiveLowStockItem()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-MON-01", Name = "Monitor Hub", Location = "TX", IsActive = true };
        var lowProduct = new Product { Id = Guid.NewGuid(), SKU = "SKU-LOW-1", Name = "Low Item", Description = "D", Category = "C", UnitPrice = 10m, ReorderThreshold = 15, ReorderQuantity = 30 };
        var healthyProduct = new Product { Id = Guid.NewGuid(), SKU = "SKU-OK-1", Name = "Healthy Item", Description = "D", Category = "C", UnitPrice = 10m, ReorderThreshold = 10, ReorderQuantity = 30 };

        db.Warehouses.Add(warehouse);
        db.Products.AddRange(lowProduct, healthyProduct);
        db.InventoryItems.AddRange(
            new InventoryItem
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouse.Id,
                ProductId = lowProduct.Id,
                QuantityOnHand = 20,
                ReservedQuantity = 10, // Available = 10 <= Threshold 15
                RowVersion = [1]
            },
            new InventoryItem
            {
                Id = Guid.NewGuid(),
                WarehouseId = warehouse.Id,
                ProductId = healthyProduct.Id,
                QuantityOnHand = 30,
                ReservedQuantity = 5, // Available = 25 > Threshold 10
                RowVersion = [1]
            });
        await db.SaveChangesAsync();

        var monitor = new LowStockMonitorService(db, clock, NullLogger<LowStockMonitorService>.Instance);

        // Act
        var firstRunCount = await monitor.ScanAndCreateAlertsAsync();
        var secondRunCount = await monitor.ScanAndCreateAlertsAsync();

        // Assert
        firstRunCount.Should().Be(1);
        secondRunCount.Should().Be(0);

        var alert = await db.ReorderAlerts.SingleAsync();
        alert.ProductId.Should().Be(lowProduct.Id);
        alert.CurrentAvailableStock.Should().Be(10);
        alert.Threshold.Should().Be(15);
        alert.Status.Should().Be(ReorderAlertStatus.Open);
    }
}
