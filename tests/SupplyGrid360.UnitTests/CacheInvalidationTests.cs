using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SupplyGrid360.Application.DTOs;
using SupplyGrid360.Application.Services;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;
using SupplyGrid360.Infrastructure.Caching;
using SupplyGrid360.UnitTests.TestHelpers;
using Xunit;

namespace SupplyGrid360.UnitTests;

public class CacheInvalidationTests
{
    [Fact]
    public async Task RedisStockCacheService_SetAndInvalidate_UsesExpectedKeyAndFiveMinuteTtl()
    {
        // Arrange
        var distributedCacheMock = new Mock<IDistributedCache>();
        DistributedCacheEntryOptions? capturedOptions = null;

        distributedCacheMock
            .Setup(c => c.SetAsync(
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((_, _, opts, _) => capturedOptions = opts)
            .Returns(Task.CompletedTask);

        var cacheService = new RedisStockCacheService(distributedCacheMock.Object, NullLogger<RedisStockCacheService>.Instance);
        var warehouseId = Guid.NewGuid();
        var dto = new StockLevelDto(
            InventoryItemId: Guid.NewGuid(),
            WarehouseId: warehouseId,
            WarehouseCode: "WH-01",
            ProductId: Guid.NewGuid(),
            SKU: "SKU-101",
            ProductName: "Pallet Jack",
            QuantityOnHand: 30,
            ReservedQuantity: 5,
            AvailableQuantity: 25,
            ReorderThreshold: 10,
            RowVersion: Convert.ToBase64String([1, 2, 3, 4]));

        var expectedKey = $"stock:{warehouseId}:SKU-101";

        // Act
        await cacheService.SetStockAsync(dto);
        await cacheService.InvalidateStockAsync(warehouseId, "sku-101");

        // Assert
        distributedCacheMock.Verify(c => c.SetAsync(
            expectedKey,
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>(),
            It.IsAny<CancellationToken>()), Times.Once);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.AbsoluteExpirationRelativeToNow.Should().Be(TimeSpan.FromMinutes(5));

        distributedCacheMock.Verify(c => c.RemoveAsync(expectedKey, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InventoryService_CacheAsideAndInvalidationFlow_ReturnsMissThenHitThenMissAfterAdjust()
    {
        // Arrange
        await using var db = TestDbContextFactory.Create();
        var memoryCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var cacheService = new RedisStockCacheService(memoryCache, NullLogger<RedisStockCacheService>.Instance);
        var clock = new FixedDateTimeProvider();

        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "WH-CACHE-01", Name = "Cache Hub", Location = "CA", IsActive = true };
        var product = new Product { Id = Guid.NewGuid(), SKU = "SKU-CACHE-99", Name = "Cached Widget", Description = "D", Category = "C", UnitPrice = 15m, ReorderThreshold = 5, ReorderQuantity = 20 };
        var item = new InventoryItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = warehouse.Id,
            ProductId = product.Id,
            QuantityOnHand = 100,
            ReservedQuantity = 10,
            RowVersion = [1, 0, 0, 0]
        };

        db.Warehouses.Add(warehouse);
        db.Products.Add(product);
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync();

        var service = new InventoryService(db, cacheService, clock);

        // 1. First read: Cache MISS -> populates cache
        var firstRead = await service.GetStockAsync(warehouse.Id, "SKU-CACHE-99");
        firstRead.IsCacheHit.Should().BeFalse();
        firstRead.Stock.AvailableQuantity.Should().Be(90);

        // Verify raw key exists in distributed cache
        var rawCachedBytes = await memoryCache.GetAsync($"stock:{warehouse.Id}:SKU-CACHE-99");
        rawCachedBytes.Should().NotBeNull();
        Encoding.UTF8.GetString(rawCachedBytes!).Should().Contain("SKU-CACHE-99");

        // 2. Second read: Cache HIT
        var secondRead = await service.GetStockAsync(warehouse.Id, "sku-cache-99");
        secondRead.IsCacheHit.Should().BeTrue();
        secondRead.Stock.AvailableQuantity.Should().Be(90);

        // 3. Stock mutation: AdjustStockAsync invalidates Redis key
        await service.AdjustStockAsync(new AdjustStockRequest(
            WarehouseId: warehouse.Id,
            SKU: "SKU-CACHE-99",
            Type: StockTransactionType.Inbound,
            QuantityDelta: 25,
            ReferenceCode: "RCV-001"));

        var afterInvalidateBytes = await memoryCache.GetAsync($"stock:{warehouse.Id}:SKU-CACHE-99");
        afterInvalidateBytes.Should().BeNull();

        // 4. Read after invalidation: Cache MISS with updated quantity
        var thirdRead = await service.GetStockAsync(warehouse.Id, "SKU-CACHE-99");
        thirdRead.IsCacheHit.Should().BeFalse();
        thirdRead.Stock.QuantityOnHand.Should().Be(125);
        thirdRead.Stock.AvailableQuantity.Should().Be(115);
    }
}
