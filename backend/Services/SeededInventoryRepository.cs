using SupplyGrid360.Backend.Models;

namespace SupplyGrid360.Backend.Services;

public interface IInventoryRepository
{
    IReadOnlyList<InventoryItemDto> GetAllItems();
    IReadOnlyList<WarehouseSummaryDto> GetWarehouseSummaries();
    IReadOnlyList<StockMovement> GetMovements(string? warehouseId, string? type, int limit);
    IReadOnlyList<PurchaseOrderRecord> GetPurchaseOrders(string? status);
    (InventoryItemDto? Item, string? Error, int StatusCode) CreateItem(CreateInventoryItemRequest request);
    (AdjustStockResponseDto? Result, string? Error, int StatusCode) AdjustStock(Guid id, AdjustStockRequest request);
    (PurchaseOrderRecord? Order, string? Error, int StatusCode) CreatePurchaseOrder(CreatePurchaseOrderRequest request);
    (PurchaseOrderRecord? Order, string? Error, int StatusCode) UpdatePurchaseOrderStatus(Guid id, UpdatePurchaseOrderStatusRequest request);
}

public sealed class SeededInventoryRepository : IInventoryRepository
{
    private readonly object _sync = new();
    private readonly List<WarehouseInfo> _warehouses;
    private readonly List<InventoryItem> _items;
    private readonly List<StockMovement> _movements;
    private readonly List<PurchaseOrderRecord> _purchaseOrders;

    public SeededInventoryRepository()
    {
        var now = DateTime.UtcNow;

        _warehouses =
        [
            new WarehouseInfo { Id = "wh-blr-01", Code = "WH-BLR-01", Name = "Bengaluru Electronics Hub", Region = "South India", CapacityUnits = 5000, IsActive = true },
            new WarehouseInfo { Id = "wh-del-02", Code = "WH-DEL-02", Name = "NCR Hardware Fulfillment", Region = "North India", CapacityUnits = 4000, IsActive = true },
            new WarehouseInfo { Id = "wh-bom-03", Code = "WH-BOM-03", Name = "Mumbai Port Logistics Center", Region = "West India", CapacityUnits = 6500, IsActive = true },
            new WarehouseInfo { Id = "wh-maa-04", Code = "WH-MAA-04", Name = "Chennai Industrial Depot", Region = "South-East India", CapacityUnits = 3500, IsActive = true }
        ];

        _items =
        [
            MakeItem("10000000-0000-0000-0000-000000000001", "ELC-IOT-401", "Industrial IoT Edge Gateway", "Electronics", "wh-blr-01", 420, 120, 285.00m, now.AddMinutes(-45)),
            MakeItem("10000000-0000-0000-0000-000000000002", "ELC-NET-210", "Managed 48-Port PoE+ Switch", "Networking", "wh-blr-01", 34, 40, 640.00m, now.AddMinutes(-120)),
            MakeItem("10000000-0000-0000-0000-000000000003", "ELC-CPU-890", "NVIDIA Jetson Orin NX Module", "Electronics", "wh-blr-01", 12, 30, 599.00m, now.AddMinutes(-30)),
            MakeItem("10000000-0000-0000-0000-000000000004", "HDW-SRV-115", "Brushless Servo Motor 750W", "Hardware", "wh-del-02", 260, 80, 310.50m, now.AddHours(-3)),
            MakeItem("10000000-0000-0000-0000-000000000005", "HDW-BRG-520", "Precision CNC Spindle Bearing", "Hardware", "wh-del-02", 52, 60, 84.00m, now.AddHours(-4)),
            MakeItem("10000000-0000-0000-0000-000000000006", "ELC-SCN-305", "Rugged 2D RF Barcode Scanner", "Peripherals", "wh-del-02", 185, 50, 175.00m, now.AddHours(-5)),
            MakeItem("10000000-0000-0000-0000-000000000007", "PWR-UPS-900", "Lithium 48V Rack UPS Module", "Power Systems", "wh-bom-03", 18, 45, 1120.00m, now.AddMinutes(-80)),
            MakeItem("10000000-0000-0000-0000-000000000008", "NET-FBR-770", "SFP+ 10G Fiber Transceiver Pack", "Networking", "wh-bom-03", 890, 200, 48.50m, now.AddHours(-2)),
            MakeItem("10000000-0000-0000-0000-000000000009", "PKG-ESD-140", "Anti-Static ESD Shielding Bags (500)", "Packaging", "wh-bom-03", 640, 150, 32.00m, now.AddHours(-6)),
            MakeItem("10000000-0000-0000-0000-000000000010", "HDW-PLC-612", "Modular DIN-Rail PLC Controller", "Automation", "wh-maa-04", 145, 45, 420.00m, now.AddHours(-1)),
            MakeItem("10000000-0000-0000-0000-000000000011", "PWR-PSU-240", "24V 20A Industrial DIN Power Supply", "Power Systems", "wh-maa-04", 28, 35, 95.00m, now.AddMinutes(-95)),
            MakeItem("10000000-0000-0000-0000-000000000012", "ELC-SEN-808", "Laser ToF Proximity Sensor Array", "Automation", "wh-maa-04", 310, 75, 132.00m, now.AddHours(-7))
        ];

        _movements =
        [
            MakeMovement(_items[2], "DISPATCH", -18, 30, 12, "Priority dispatch to Bengaluru assembly line #4", "Arjun Mehta", now.AddMinutes(-30)),
            MakeMovement(_items[0], "RESTOCK", 120, 300, 420, "Inbound shipment PO-88412 received", "Priya Nair", now.AddMinutes(-45)),
            MakeMovement(_items[6], "DISPATCH", -14, 32, 18, "Rack battery replacement dispatch — Mumbai DC2", "Rohan Kulkarni", now.AddMinutes(-80)),
            MakeMovement(_items[10], "DISPATCH", -12, 40, 28, "Panel build order #CH-209", "Karthik Iyer", now.AddMinutes(-95)),
            MakeMovement(_items[1], "DISPATCH", -16, 50, 34, "Campus network refresh batch", "Priya Nair", now.AddMinutes(-120)),
            MakeMovement(_items[7], "RESTOCK", 250, 640, 890, "Vendor replenishment — Apex Optics", "Rohan Kulkarni", now.AddHours(-2)),
            MakeMovement(_items[3], "RESTOCK", 60, 200, 260, "Scheduled quarterly restock", "Neha Sharma", now.AddHours(-3)),
            MakeMovement(_items[4], "DISPATCH", -28, 80, 52, "CNC maintenance spares requisition", "Neha Sharma", now.AddHours(-4))
        ];

        _purchaseOrders =
        [
            new PurchaseOrderRecord
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000001"),
                OrderNumber = "PO-2026-8842",
                SupplierName = "Apex Semiconductor Corp",
                ItemId = _items[2].Id,
                Sku = _items[2].Sku,
                ItemName = _items[2].Name,
                WarehouseId = _items[2].WarehouseId,
                WarehouseName = _items[2].WarehouseName,
                QuantityOrdered = 45,
                UnitCost = _items[2].UnitCost,
                Status = "Dispatched",
                CreatedAtUtc = now.AddHours(-10)
            },
            new PurchaseOrderRecord
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
                OrderNumber = "PO-2026-8845",
                SupplierName = "VoltGrid Power Systems",
                ItemId = _items[6].Id,
                Sku = _items[6].Sku,
                ItemName = _items[6].Name,
                WarehouseId = _items[6].WarehouseId,
                WarehouseName = _items[6].WarehouseName,
                QuantityOrdered = 60,
                UnitCost = _items[6].UnitCost,
                Status = "Submitted",
                CreatedAtUtc = now.AddHours(-5)
            }
        ];
    }

    public IReadOnlyList<InventoryItemDto> GetAllItems()
    {
        lock (_sync)
        {
            return _items
                .OrderByDescending(i => i.UpdatedAtUtc)
                .Select(ToDto)
                .ToList();
        }
    }

    public IReadOnlyList<WarehouseSummaryDto> GetWarehouseSummaries()
    {
        lock (_sync)
        {
            return _warehouses.Select(w =>
            {
                var warehouseItems = _items.Where(i => i.WarehouseId == w.Id).ToList();
                var totalUnits = warehouseItems.Sum(i => i.Quantity);
                var utilization = w.CapacityUnits <= 0
                    ? 0
                    : Math.Round((double)totalUnits / w.CapacityUnits * 100, 1);

                return new WarehouseSummaryDto(
                    Id: w.Id,
                    Code: w.Code,
                    Name: w.Name,
                    Region: w.Region,
                    CapacityUnits: w.CapacityUnits,
                    TotalSkus: warehouseItems.Count,
                    TotalUnits: totalUnits,
                    UtilizationPercent: Math.Min(100, utilization),
                    LowStockAlerts: warehouseItems.Count(i => i.Status == "Low Stock"),
                    CriticalAlerts: warehouseItems.Count(i => i.Status == "Critical"),
                    IsActive: w.IsActive);
            }).ToList();
        }
    }

    public IReadOnlyList<StockMovement> GetMovements(string? warehouseId, string? type, int limit)
    {
        lock (_sync)
        {
            IEnumerable<StockMovement> query = _movements;

            if (!string.IsNullOrWhiteSpace(warehouseId))
            {
                query = query.Where(m => m.WarehouseId.Equals(warehouseId.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(m => m.Type.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            return query
                .OrderByDescending(m => m.CreatedAtUtc)
                .Take(Math.Clamp(limit, 1, 100))
                .ToList();
        }
    }

    public (InventoryItemDto? Item, string? Error, int StatusCode) CreateItem(CreateInventoryItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Sku) || string.IsNullOrWhiteSpace(request.Name))
        {
            return (null, "SKU and Name are required.", StatusCodes.Status400BadRequest);
        }

        if (request.Quantity < 0 || request.ReorderThreshold < 0 || request.UnitCost < 0)
        {
            return (null, "Quantity, ReorderThreshold, and UnitCost must be non-negative.", StatusCodes.Status400BadRequest);
        }

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();

        lock (_sync)
        {
            var warehouse = _warehouses.FirstOrDefault(w =>
                w.Id.Equals(request.WarehouseId.Trim(), StringComparison.OrdinalIgnoreCase));

            if (warehouse is null)
            {
                return (null, $"Warehouse '{request.WarehouseId}' was not found.", StatusCodes.Status404NotFound);
            }

            if (_items.Any(i => i.Sku.Equals(normalizedSku, StringComparison.OrdinalIgnoreCase)))
            {
                return (null, $"SKU '{normalizedSku}' already exists.", StatusCodes.Status409Conflict);
            }

            var now = DateTime.UtcNow;
            var item = new InventoryItem
            {
                Id = Guid.NewGuid(),
                Sku = normalizedSku,
                Name = request.Name.Trim(),
                Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim(),
                WarehouseId = warehouse.Id,
                WarehouseName = warehouse.Name,
                Quantity = request.Quantity,
                ReorderThreshold = request.ReorderThreshold,
                UnitCost = request.UnitCost,
                UpdatedAtUtc = now
            };

            _items.Add(item);

            if (item.Quantity > 0)
            {
                _movements.Insert(0, new StockMovement
                {
                    Id = Guid.NewGuid(),
                    ItemId = item.Id,
                    Sku = item.Sku,
                    ItemName = item.Name,
                    WarehouseId = item.WarehouseId,
                    WarehouseName = item.WarehouseName,
                    Type = "RESTOCK",
                    QuantityDelta = item.Quantity,
                    PreviousQuantity = 0,
                    NewQuantity = item.Quantity,
                    Reason = "Initial SKU onboarding stock",
                    PerformedBy = "System Admin",
                    CreatedAtUtc = now
                });
            }

            return (ToDto(item), null, StatusCodes.Status201Created);
        }
    }

    public (AdjustStockResponseDto? Result, string? Error, int StatusCode) AdjustStock(Guid id, AdjustStockRequest request)
    {
        if (request.Quantity <= 0)
        {
            return (null, "Adjustment quantity must be greater than zero.", StatusCodes.Status400BadRequest);
        }

        var normalizedType = request.Type.Trim().ToUpperInvariant();
        if (normalizedType is not ("RESTOCK" or "DISPATCH"))
        {
            return (null, "Type must be either 'RESTOCK' or 'DISPATCH'.", StatusCodes.Status400BadRequest);
        }

        lock (_sync)
        {
            var item = _items.FirstOrDefault(i => i.Id == id);
            if (item is null)
            {
                return (null, $"Inventory item '{id}' was not found.", StatusCodes.Status404NotFound);
            }

            var previousQty = item.Quantity;
            var delta = normalizedType == "RESTOCK" ? request.Quantity : -request.Quantity;
            var nextQty = previousQty + delta;

            if (nextQty < 0)
            {
                return (null, $"Insufficient stock for '{item.Sku}'. Available: {previousQty}, Requested dispatch: {request.Quantity}.", StatusCodes.Status409Conflict);
            }

            var now = DateTime.UtcNow;
            item.Quantity = nextQty;
            item.UpdatedAtUtc = now;

            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                ItemId = item.Id,
                Sku = item.Sku,
                ItemName = item.Name,
                WarehouseId = item.WarehouseId,
                WarehouseName = item.WarehouseName,
                Type = normalizedType,
                QuantityDelta = delta,
                PreviousQuantity = previousQty,
                NewQuantity = nextQty,
                Reason = string.IsNullOrWhiteSpace(request.Reason)
                    ? (normalizedType == "RESTOCK" ? "Manual warehouse restock" : "Manual order dispatch")
                    : request.Reason.Trim(),
                PerformedBy = string.IsNullOrWhiteSpace(request.PerformedBy) ? "Operations Lead" : request.PerformedBy.Trim(),
                CreatedAtUtc = now
            };

            _movements.Insert(0, movement);

            return (new AdjustStockResponseDto(ToDto(item), movement), null, StatusCodes.Status200OK);
        }
    }

    public IReadOnlyList<PurchaseOrderRecord> GetPurchaseOrders(string? status)
    {
        lock (_sync)
        {
            IEnumerable<PurchaseOrderRecord> query = _purchaseOrders;
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(po => po.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            return query.OrderByDescending(po => po.CreatedAtUtc).ToList();
        }
    }

    public (PurchaseOrderRecord? Order, string? Error, int StatusCode) CreatePurchaseOrder(CreatePurchaseOrderRequest request)
    {
        if (request.QuantityOrdered <= 0)
        {
            return (null, "QuantityOrdered must be greater than zero.", StatusCodes.Status400BadRequest);
        }

        lock (_sync)
        {
            var item = _items.FirstOrDefault(i => i.Id == request.ItemId);
            if (item is null)
            {
                return (null, $"Inventory item '{request.ItemId}' was not found.", StatusCodes.Status404NotFound);
            }

            var now = DateTime.UtcNow;
            var order = new PurchaseOrderRecord
            {
                Id = Guid.NewGuid(),
                OrderNumber = $"PO-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
                SupplierName = string.IsNullOrWhiteSpace(request.SupplierName)
                    ? "Apex Industrial Supply"
                    : request.SupplierName.Trim(),
                ItemId = item.Id,
                Sku = item.Sku,
                ItemName = item.Name,
                WarehouseId = item.WarehouseId,
                WarehouseName = item.WarehouseName,
                QuantityOrdered = request.QuantityOrdered,
                UnitCost = item.UnitCost,
                Status = "Draft",
                CreatedAtUtc = now
            };

            _purchaseOrders.Insert(0, order);
            return (order, null, StatusCodes.Status201Created);
        }
    }

    public (PurchaseOrderRecord? Order, string? Error, int StatusCode) UpdatePurchaseOrderStatus(
        Guid id,
        UpdatePurchaseOrderStatusRequest request)
    {
        var next = request.Status?.Trim() ?? string.Empty;

        lock (_sync)
        {
            var po = _purchaseOrders.FirstOrDefault(p => p.Id == id);
            if (po is null)
            {
                return (null, $"Purchase order '{id}' was not found.", StatusCodes.Status404NotFound);
            }

            var allowed = po.Status switch
            {
                "Draft" => new[] { "Submitted", "Cancelled" },
                "Submitted" => new[] { "Dispatched", "Cancelled" },
                "Dispatched" => new[] { "Received", "Cancelled" },
                _ => Array.Empty<string>()
            };

            var matched = allowed.FirstOrDefault(s => s.Equals(next, StringComparison.OrdinalIgnoreCase));
            if (matched is null)
            {
                return (null, $"Cannot transition purchase order from '{po.Status}' to '{next}'.", StatusCodes.Status409Conflict);
            }

            po.Status = matched;

            if (matched == "Received")
            {
                var now = DateTime.UtcNow;
                po.ReceivedAtUtc = now;

                var item = _items.FirstOrDefault(i => i.Id == po.ItemId);
                if (item is not null)
                {
                    var prev = item.Quantity;
                    item.Quantity += po.QuantityOrdered;
                    item.UpdatedAtUtc = now;

                    _movements.Insert(0, new StockMovement
                    {
                        Id = Guid.NewGuid(),
                        ItemId = item.Id,
                        Sku = item.Sku,
                        ItemName = item.Name,
                        WarehouseId = item.WarehouseId,
                        WarehouseName = item.WarehouseName,
                        Type = "RESTOCK",
                        QuantityDelta = po.QuantityOrdered,
                        PreviousQuantity = prev,
                        NewQuantity = item.Quantity,
                        Reason = $"Received Purchase Order {po.OrderNumber} ({po.SupplierName})",
                        PerformedBy = "PO Receiving Desk",
                        CreatedAtUtc = now
                    });
                }
            }

            return (po, null, StatusCodes.Status200OK);
        }
    }

    private InventoryItem MakeItem(
        string id,
        string sku,
        string name,
        string category,
        string warehouseId,
        int quantity,
        int threshold,
        decimal unitCost,
        DateTime updatedAtUtc)
    {
        var wh = _warehouses.First(w => w.Id == warehouseId);
        return new InventoryItem
        {
            Id = Guid.Parse(id),
            Sku = sku,
            Name = name,
            Category = category,
            WarehouseId = wh.Id,
            WarehouseName = wh.Name,
            Quantity = quantity,
            ReorderThreshold = threshold,
            UnitCost = unitCost,
            UpdatedAtUtc = updatedAtUtc
        };
    }

    private static StockMovement MakeMovement(
        InventoryItem item,
        string type,
        int delta,
        int prev,
        int next,
        string reason,
        string actor,
        DateTime createdAtUtc) =>
        new()
        {
            Id = Guid.NewGuid(),
            ItemId = item.Id,
            Sku = item.Sku,
            ItemName = item.Name,
            WarehouseId = item.WarehouseId,
            WarehouseName = item.WarehouseName,
            Type = type,
            QuantityDelta = delta,
            PreviousQuantity = prev,
            NewQuantity = next,
            Reason = reason,
            PerformedBy = actor,
            CreatedAtUtc = createdAtUtc
        };

    private static InventoryItemDto ToDto(InventoryItem item) =>
        new(
            item.Id,
            item.Sku,
            item.Name,
            item.Category,
            item.WarehouseId,
            item.WarehouseName,
            item.Quantity,
            item.ReorderThreshold,
            item.UnitCost,
            item.Status,
            item.UpdatedAtUtc);
}
