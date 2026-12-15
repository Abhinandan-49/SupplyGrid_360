using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Domain.Entities;
using SupplyGrid360.Domain.Enums;

namespace SupplyGrid360.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        AppDbContext dbContext,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task MigrateAndSeedAsync(bool seedSampleData, CancellationToken cancellationToken = default)
    {
        if (_dbContext.Database.IsRelational())
        {
            await _dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await _dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SeedUsersAsync(cancellationToken);

        if (seedSampleData)
        {
            await SeedDomainDataAsync(cancellationToken);
        }
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.AppUsers.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = _dateTimeProvider.UtcNow;
        var users = new List<AppUser>
        {
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                Email = "admin@supplygrid360.io",
                FullName = "SupplyGrid System Admin",
                PasswordHash = _passwordHasher.Hash("Admin@123!"),
                Role = UserRole.Admin,
                IsActive = true,
                CreatedAtUtc = now
            },
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                Email = "manager@supplygrid360.io",
                FullName = "East Coast Warehouse Manager",
                PasswordHash = _passwordHasher.Hash("Manager@123!"),
                Role = UserRole.WarehouseManager,
                IsActive = true,
                CreatedAtUtc = now
            },
            new()
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111103"),
                Email = "viewer@supplygrid360.io",
                FullName = "Supply Chain Analyst",
                PasswordHash = _passwordHasher.Hash("Viewer@123!"),
                Role = UserRole.Viewer,
                IsActive = true,
                CreatedAtUtc = now
            }
        };

        _dbContext.AppUsers.AddRange(users);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} default application users.", users.Count);
    }

    private async Task SeedDomainDataAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Warehouses.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = _dateTimeProvider.UtcNow;

        var whEast = new Warehouse
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            Code = "WH-EAST-01",
            Name = "East Coast Distribution Hub",
            Location = "Newark, NJ, USA",
            IsActive = true
        };

        var whWest = new Warehouse
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
            Code = "WH-WEST-02",
            Name = "West Coast Fulfillment Center",
            Location = "Oakland, CA, USA",
            IsActive = true
        };

        _dbContext.Warehouses.AddRange(whEast, whWest);

        var products = new List<Product>
        {
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333301"), SKU = "SKU-IND-101", Name = "Heavy-Duty Pallet Jack", Description = "5500 lb capacity hydraulic pallet jack", Category = "Material Handling", UnitPrice = 449.99m, ReorderThreshold = 10, ReorderQuantity = 15 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333302"), SKU = "SKU-IND-102", Name = "Barcode Laser Scanner", Description = "Wireless rugged 2D warehouse scanner", Category = "Electronics", UnitPrice = 189.50m, ReorderThreshold = 20, ReorderQuantity = 30 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333303"), SKU = "SKU-IND-103", Name = "Stretch Wrap Film Roll", Description = "80-gauge 18x1500 ft pallet wrap", Category = "Packaging", UnitPrice = 24.75m, ReorderThreshold = 50, ReorderQuantity = 100 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333304"), SKU = "SKU-IND-104", Name = "Thermal Shipping Labels (Case)", Description = "4x6 direct thermal labels, 4000/case", Category = "Packaging", UnitPrice = 42.00m, ReorderThreshold = 30, ReorderQuantity = 60 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333305"), SKU = "SKU-IND-105", Name = "Steel Safety Bollard", Description = "42-inch powder-coated yellow rack guard", Category = "Safety", UnitPrice = 115.00m, ReorderThreshold = 15, ReorderQuantity = 25 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333306"), SKU = "SKU-IND-106", Name = "RFID Pallet Tag Pack", Description = "UHF Gen2 adhesive pallet tags (100-pack)", Category = "Electronics", UnitPrice = 78.25m, ReorderThreshold = 25, ReorderQuantity = 50 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333307"), SKU = "SKU-IND-107", Name = "Corrugated Shipping Box 18x14x12", Description = "ECT-32 double-wall carton bundle (25/pack)", Category = "Packaging", UnitPrice = 36.50m, ReorderThreshold = 40, ReorderQuantity = 80 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333308"), SKU = "SKU-IND-108", Name = "Forklift Lithium Battery Pack", Description = "48V 300Ah fast-charge industrial battery", Category = "Material Handling", UnitPrice = 3250.00m, ReorderThreshold = 4, ReorderQuantity = 6 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333309"), SKU = "SKU-IND-109", Name = "High-Vis ANSI Safety Vest", Description = "Class 2 breathable mesh reflective vest", Category = "Safety", UnitPrice = 14.99m, ReorderThreshold = 35, ReorderQuantity = 75 },
            new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333310"), SKU = "SKU-IND-110", Name = "Industrial Dock Plate", Description = "Aluminum 36x48 dock plate, 4000 lb rating", Category = "Material Handling", UnitPrice = 395.00m, ReorderThreshold = 6, ReorderQuantity = 10 }
        };

        _dbContext.Products.AddRange(products);

        var suppliers = new List<Supplier>
        {
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                Name = "Apex Industrial Supply",
                ContactEmail = "orders@apexindustrial.example.com",
                LeadTimeDays = 5,
                IsActive = true
            },
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444402"),
                Name = "Global Freight Logistics",
                ContactEmail = "fulfillment@globalfreight.example.com",
                LeadTimeDays = 8,
                IsActive = true
            }
        };

        _dbContext.Suppliers.AddRange(suppliers);

        // Seed inventory across both warehouses; two items are intentionally at/below threshold to trigger alerts immediately.
        var stockSeedPlan = new List<(Warehouse Warehouse, Product Product, int OnHand, int Reserved)>
        {
            // WH-EAST-01
            (whEast, products[0], 25, 3),
            (whEast, products[1], 12, 4), // Available = 8 <= Threshold 20 (LOW STOCK #1)
            (whEast, products[2], 140, 20),
            (whEast, products[3], 85, 10),
            (whEast, products[4], 32, 0),
            (whEast, products[5], 60, 5),
            (whEast, products[6], 110, 15),
            (whEast, products[7], 10, 1),
            (whEast, products[8], 90, 5),
            (whEast, products[9], 14, 2),

            // WH-WEST-02
            (whWest, products[0], 18, 2),
            (whWest, products[1], 45, 5),
            (whWest, products[2], 95, 10),
            (whWest, products[3], 22, 6), // Available = 16 <= Threshold 30 (LOW STOCK #2)
            (whWest, products[4], 28, 3),
            (whWest, products[5], 50, 0)
        };

        var inventoryItems = new List<InventoryItem>();
        var transactions = new List<StockTransaction>();

        foreach (var (warehouse, product, onHand, reserved) in stockSeedPlan)
        {
            var itemId = Guid.NewGuid();
            inventoryItems.Add(new InventoryItem
            {
                Id = itemId,
                WarehouseId = warehouse.Id,
                ProductId = product.Id,
                QuantityOnHand = onHand,
                ReservedQuantity = reserved
            });

            transactions.Add(new StockTransaction
            {
                Id = Guid.NewGuid(),
                InventoryItemId = itemId,
                Type = StockTransactionType.Inbound,
                QuantityDelta = onHand,
                ReferenceCode = "SEED-INIT",
                Notes = $"Initial seeded stock for {warehouse.Code} / {product.SKU}",
                CreatedAtUtc = now
            });
        }

        _dbContext.InventoryItems.AddRange(inventoryItems);
        _dbContext.StockTransactions.AddRange(transactions);

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Seeded {WarehouseCount} warehouses, {ProductCount} products, {SupplierCount} suppliers, and {InventoryCount} inventory items.",
            2, products.Count, suppliers.Count, inventoryItems.Count);
    }
}
