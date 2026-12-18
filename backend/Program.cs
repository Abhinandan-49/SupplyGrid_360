using Microsoft.AspNetCore.Mvc;
using SupplyGrid360.Backend.Models;
using SupplyGrid360.Backend.Services;

var builder = WebApplication.CreateBuilder(args);

var redisConnection = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "SupplyGrid 360 API",
        Version = "v1",
        Description = "Warehouse stock-tracking and supply chain Minimal API backed by Redis cache-aside."
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin)) return false;
                if (allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) return true;

                if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                {
                    return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                        || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                        || uri.Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase);
                }

                return false;
            })
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("X-Cache");
    });
});

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
});

builder.Services.AddHealthChecks()
    .AddRedis(redisConnection, name: "redis");

builder.Services.AddSingleton<IInventoryRepository, SeededInventoryRepository>();
builder.Services.AddScoped<IInventoryCacheService, RedisInventoryCacheService>();

var app = builder.Build();

app.UseCors("FrontendCors");

app.UseSwagger();
app.UseSwaggerUI();

app.MapHealthChecks("/health");

app.MapGet("/api/inventory", async (
    HttpContext httpContext,
    IInventoryRepository repo,
    IInventoryCacheService cache,
    string? search = null,
    string? category = null,
    string? warehouseId = null,
    string? status = null,
    bool? lowStockOnly = null,
    CancellationToken ct = default) =>
{
    var (cachedItems, isHit) = await cache.GetAsync<List<InventoryItemDto>>(
        RedisInventoryCacheService.InventoryCacheKey, ct);

    IReadOnlyList<InventoryItemDto> allItems;
    if (isHit && cachedItems is not null)
    {
        allItems = cachedItems;
        httpContext.Response.Headers["X-Cache"] = "HIT";
    }
    else
    {
        allItems = repo.GetAllItems();
        await cache.SetAsync(RedisInventoryCacheService.InventoryCacheKey, allItems, ct: ct);
        httpContext.Response.Headers["X-Cache"] = "MISS";
    }

    IEnumerable<InventoryItemDto> filtered = allItems;

    if (!string.IsNullOrWhiteSpace(search))
    {
        var term = search.Trim();
        filtered = filtered.Where(i =>
            i.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            i.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            i.Category.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
    {
        filtered = filtered.Where(i => i.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    if (!string.IsNullOrWhiteSpace(warehouseId) && !warehouseId.Equals("All", StringComparison.OrdinalIgnoreCase))
    {
        filtered = filtered.Where(i => i.WarehouseId.Equals(warehouseId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
    {
        filtered = filtered.Where(i => i.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    if (lowStockOnly == true)
    {
        filtered = filtered.Where(i => i.Status is "Low Stock" or "Critical");
    }

    var filteredList = filtered.ToList();

    var summary = new DashboardKpiDto(
        TotalSkus: allItems.Count,
        TotalStockUnits: allItems.Sum(i => i.Quantity),
        LowStockAlerts: allItems.Count(i => i.Status is "Low Stock" or "Critical"),
        CriticalAlerts: allItems.Count(i => i.Status == "Critical"),
        ActiveWarehouses: repo.GetWarehouseSummaries().Count(w => w.IsActive),
        TotalInventoryValue: allItems.Sum(i => i.Quantity * i.UnitCost));

    return Results.Ok(new InventoryResponseDto(filteredList, summary, filteredList.Count));
})
.WithName("GetInventory")
.WithTags("Inventory");

app.MapPost("/api/inventory", async (
    [FromBody] CreateInventoryItemRequest request,
    IInventoryRepository repo,
    IInventoryCacheService cache,
    CancellationToken ct) =>
{
    var (created, error, statusCode) = repo.CreateItem(request);
    if (created is null)
    {
        return Results.Problem(detail: error, statusCode: statusCode);
    }

    await cache.InvalidateInventoryAndWarehousesAsync(ct);
    return Results.Created($"/api/inventory/{created.Id}", created);
})
.WithName("CreateInventoryItem")
.WithTags("Inventory");

app.MapPatch("/api/inventory/{id:guid}/stock", async (
    Guid id,
    [FromBody] AdjustStockRequest request,
    IInventoryRepository repo,
    IInventoryCacheService cache,
    CancellationToken ct) =>
{
    var (result, error, statusCode) = repo.AdjustStock(id, request);
    if (result is null)
    {
        return Results.Problem(detail: error, statusCode: statusCode);
    }

    await cache.InvalidateInventoryAndWarehousesAsync(ct);
    return Results.Ok(result);
})
.WithName("AdjustInventoryStock")
.WithTags("Inventory");

app.MapGet("/api/warehouses", async (
    HttpContext httpContext,
    IInventoryRepository repo,
    IInventoryCacheService cache,
    CancellationToken ct = default) =>
{
    var (cached, isHit) = await cache.GetAsync<List<WarehouseSummaryDto>>(
        RedisInventoryCacheService.WarehousesCacheKey, ct);

    if (isHit && cached is not null)
    {
        httpContext.Response.Headers["X-Cache"] = "HIT";
        return Results.Ok(cached);
    }

    var summaries = repo.GetWarehouseSummaries();
    await cache.SetAsync(RedisInventoryCacheService.WarehousesCacheKey, summaries, ct: ct);
    httpContext.Response.Headers["X-Cache"] = "MISS";

    return Results.Ok(summaries);
})
.WithName("GetWarehouses")
.WithTags("Warehouses");

app.MapGet("/api/movements", (
    IInventoryRepository repo,
    string? warehouseId = null,
    string? type = null,
    int limit = 25) =>
{
    return Results.Ok(repo.GetMovements(warehouseId, type, limit));
})
.WithName("GetStockMovements")
.WithTags("Movements");

app.MapGet("/api/purchase-orders", (
    IInventoryRepository repo,
    string? status = null) =>
{
    return Results.Ok(repo.GetPurchaseOrders(status));
})
.WithName("GetPurchaseOrders")
.WithTags("Purchase Orders");

app.MapPost("/api/purchase-orders", (
    [FromBody] CreatePurchaseOrderRequest request,
    IInventoryRepository repo) =>
{
    var (order, error, statusCode) = repo.CreatePurchaseOrder(request);
    if (order is null)
    {
        return Results.Problem(detail: error, statusCode: statusCode);
    }

    return Results.Created($"/api/purchase-orders/{order.Id}", order);
})
.WithName("CreatePurchaseOrder")
.WithTags("Purchase Orders");

app.MapPatch("/api/purchase-orders/{id:guid}/status", async (
    Guid id,
    [FromBody] UpdatePurchaseOrderStatusRequest request,
    IInventoryRepository repo,
    IInventoryCacheService cache,
    CancellationToken ct) =>
{
    var (order, error, statusCode) = repo.UpdatePurchaseOrderStatus(id, request);
    if (order is null)
    {
        return Results.Problem(detail: error, statusCode: statusCode);
    }

    if (order.Status == "Received")
    {
        await cache.InvalidateInventoryAndWarehousesAsync(ct);
    }

    return Results.Ok(order);
})
.WithName("UpdatePurchaseOrderStatus")
.WithTags("Purchase Orders");

app.Run();
