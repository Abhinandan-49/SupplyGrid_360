import type {
  AdjustStockPayload,
  AdjustStockResponse,
  CreateInventoryPayload,
  CreatePurchaseOrderPayload,
  DashboardKpi,
  InventoryItem,
  InventoryResponse,
  PurchaseOrder,
  PurchaseOrderStatus,
  StockMovement,
  StockStatus,
  WarehouseSummary,
} from "@/types/inventory";

interface WarehouseSeed {
  id: string;
  code: string;
  name: string;
  region: string;
  capacityUnits: number;
  isActive: boolean;
}

interface InternalItem {
  id: string;
  sku: string;
  name: string;
  category: string;
  warehouseId: string;
  warehouseName: string;
  quantity: number;
  reorderThreshold: number;
  unitCost: number;
  updatedAtUtc: string;
}

interface SupplyGridFallbackState {
  warehouses: WarehouseSeed[];
  items: InternalItem[];
  movements: StockMovement[];
  purchaseOrders: PurchaseOrder[];
  cacheWarm: {
    inventory: boolean;
    warehouses: boolean;
  };
}

declare global {
  var __supplyGridFallbackStore: SupplyGridFallbackState | undefined;
}

export function calculateStatus(quantity: number, reorderThreshold: number): StockStatus {
  if (quantity <= 0 || quantity <= Math.max(1, Math.floor(reorderThreshold / 2))) {
    return "Critical";
  }
  if (quantity <= reorderThreshold) {
    return "Low Stock";
  }
  return "In Stock";
}

function toDto(item: InternalItem): InventoryItem {
  return {
    ...item,
    status: calculateStatus(item.quantity, item.reorderThreshold),
  };
}

function createInitialState(): SupplyGridFallbackState {
  const now = Date.now();
  const minsAgo = (m: number) => new Date(now - m * 60_000).toISOString();

  const warehouses: WarehouseSeed[] = [
    { id: "wh-blr-01", code: "WH-BLR-01", name: "Bengaluru Electronics Hub", region: "South India", capacityUnits: 5000, isActive: true },
    { id: "wh-del-02", code: "WH-DEL-02", name: "NCR Hardware Fulfillment", region: "North India", capacityUnits: 4000, isActive: true },
    { id: "wh-bom-03", code: "WH-BOM-03", name: "Mumbai Port Logistics Center", region: "West India", capacityUnits: 6500, isActive: true },
    { id: "wh-maa-04", code: "WH-MAA-04", name: "Chennai Industrial Depot", region: "South-East India", capacityUnits: 3500, isActive: true },
  ];

  const warehouseMap = new Map(warehouses.map((w) => [w.id, w.name]));

  const items: InternalItem[] = [
    { id: "10000000-0000-0000-0000-000000000001", sku: "ELC-IOT-401", name: "Industrial IoT Edge Gateway", category: "Electronics", warehouseId: "wh-blr-01", warehouseName: warehouseMap.get("wh-blr-01")!, quantity: 420, reorderThreshold: 120, unitCost: 285.0, updatedAtUtc: minsAgo(45) },
    { id: "10000000-0000-0000-0000-000000000002", sku: "ELC-NET-210", name: "Managed 48-Port PoE+ Switch", category: "Networking", warehouseId: "wh-blr-01", warehouseName: warehouseMap.get("wh-blr-01")!, quantity: 34, reorderThreshold: 40, unitCost: 640.0, updatedAtUtc: minsAgo(120) },
    { id: "10000000-0000-0000-0000-000000000003", sku: "ELC-CPU-890", name: "NVIDIA Jetson Orin NX Module", category: "Electronics", warehouseId: "wh-blr-01", warehouseName: warehouseMap.get("wh-blr-01")!, quantity: 12, reorderThreshold: 30, unitCost: 599.0, updatedAtUtc: minsAgo(30) },
    { id: "10000000-0000-0000-0000-000000000004", sku: "HDW-SRV-115", name: "Brushless Servo Motor 750W", category: "Hardware", warehouseId: "wh-del-02", warehouseName: warehouseMap.get("wh-del-02")!, quantity: 260, reorderThreshold: 80, unitCost: 310.5, updatedAtUtc: minsAgo(180) },
    { id: "10000000-0000-0000-0000-000000000005", sku: "HDW-BRG-520", name: "Precision CNC Spindle Bearing", category: "Hardware", warehouseId: "wh-del-02", warehouseName: warehouseMap.get("wh-del-02")!, quantity: 52, reorderThreshold: 60, unitCost: 84.0, updatedAtUtc: minsAgo(240) },
    { id: "10000000-0000-0000-0000-000000000006", sku: "ELC-SCN-305", name: "Rugged 2D RF Barcode Scanner", category: "Peripherals", warehouseId: "wh-del-02", warehouseName: warehouseMap.get("wh-del-02")!, quantity: 185, reorderThreshold: 50, unitCost: 175.0, updatedAtUtc: minsAgo(300) },
    { id: "10000000-0000-0000-0000-000000000007", sku: "PWR-UPS-900", name: "Lithium 48V Rack UPS Module", category: "Power Systems", warehouseId: "wh-bom-03", warehouseName: warehouseMap.get("wh-bom-03")!, quantity: 18, reorderThreshold: 45, unitCost: 1120.0, updatedAtUtc: minsAgo(80) },
    { id: "10000000-0000-0000-0000-000000000008", sku: "NET-FBR-770", name: "SFP+ 10G Fiber Transceiver Pack", category: "Networking", warehouseId: "wh-bom-03", warehouseName: warehouseMap.get("wh-bom-03")!, quantity: 890, reorderThreshold: 200, unitCost: 48.5, updatedAtUtc: minsAgo(120) },
    { id: "10000000-0000-0000-0000-000000000009", sku: "PKG-ESD-140", name: "Anti-Static ESD Shielding Bags (500)", category: "Packaging", warehouseId: "wh-bom-03", warehouseName: warehouseMap.get("wh-bom-03")!, quantity: 640, reorderThreshold: 150, unitCost: 32.0, updatedAtUtc: minsAgo(360) },
    { id: "10000000-0000-0000-0000-000000000010", sku: "HDW-PLC-612", name: "Modular DIN-Rail PLC Controller", category: "Automation", warehouseId: "wh-maa-04", warehouseName: warehouseMap.get("wh-maa-04")!, quantity: 145, reorderThreshold: 45, unitCost: 420.0, updatedAtUtc: minsAgo(60) },
    { id: "10000000-0000-0000-0000-000000000011", sku: "PWR-PSU-240", name: "24V 20A Industrial DIN Power Supply", category: "Power Systems", warehouseId: "wh-maa-04", warehouseName: warehouseMap.get("wh-maa-04")!, quantity: 28, reorderThreshold: 35, unitCost: 95.0, updatedAtUtc: minsAgo(95) },
    { id: "10000000-0000-0000-0000-000000000012", sku: "ELC-SEN-808", name: "Laser ToF Proximity Sensor Array", category: "Automation", warehouseId: "wh-maa-04", warehouseName: warehouseMap.get("wh-maa-04")!, quantity: 310, reorderThreshold: 75, unitCost: 132.0, updatedAtUtc: minsAgo(420) },
  ];

  const movements: StockMovement[] = [
    { id: crypto.randomUUID(), itemId: items[2].id, sku: items[2].sku, itemName: items[2].name, warehouseId: items[2].warehouseId, warehouseName: items[2].warehouseName, type: "DISPATCH", quantityDelta: -18, previousQuantity: 30, newQuantity: 12, reason: "Priority dispatch to Bengaluru assembly line #4", performedBy: "Arjun Mehta", createdAtUtc: minsAgo(30) },
    { id: crypto.randomUUID(), itemId: items[0].id, sku: items[0].sku, itemName: items[0].name, warehouseId: items[0].warehouseId, warehouseName: items[0].warehouseName, type: "RESTOCK", quantityDelta: 120, previousQuantity: 300, newQuantity: 420, reason: "Inbound shipment PO-88412 received", performedBy: "Priya Nair", createdAtUtc: minsAgo(45) },
    { id: crypto.randomUUID(), itemId: items[6].id, sku: items[6].sku, itemName: items[6].name, warehouseId: items[6].warehouseId, warehouseName: items[6].warehouseName, type: "DISPATCH", quantityDelta: -14, previousQuantity: 32, newQuantity: 18, reason: "Rack battery replacement dispatch — Mumbai DC2", performedBy: "Rohan Kulkarni", createdAtUtc: minsAgo(80) },
    { id: crypto.randomUUID(), itemId: items[10].id, sku: items[10].sku, itemName: items[10].name, warehouseId: items[10].warehouseId, warehouseName: items[10].warehouseName, type: "DISPATCH", quantityDelta: -12, previousQuantity: 40, newQuantity: 28, reason: "Panel build order #CH-209", performedBy: "Karthik Iyer", createdAtUtc: minsAgo(95) },
    { id: crypto.randomUUID(), itemId: items[1].id, sku: items[1].sku, itemName: items[1].name, warehouseId: items[1].warehouseId, warehouseName: items[1].warehouseName, type: "DISPATCH", quantityDelta: -16, previousQuantity: 50, newQuantity: 34, reason: "Campus network refresh batch", performedBy: "Priya Nair", createdAtUtc: minsAgo(120) },
    { id: crypto.randomUUID(), itemId: items[7].id, sku: items[7].sku, itemName: items[7].name, warehouseId: items[7].warehouseId, warehouseName: items[7].warehouseName, type: "RESTOCK", quantityDelta: 250, previousQuantity: 640, newQuantity: 890, reason: "Vendor replenishment — Apex Optics", performedBy: "Rohan Kulkarni", createdAtUtc: minsAgo(120) },
    { id: crypto.randomUUID(), itemId: items[3].id, sku: items[3].sku, itemName: items[3].name, warehouseId: items[3].warehouseId, warehouseName: items[3].warehouseName, type: "RESTOCK", quantityDelta: 60, previousQuantity: 200, newQuantity: 260, reason: "Scheduled quarterly restock", performedBy: "Neha Sharma", createdAtUtc: minsAgo(180) },
    { id: crypto.randomUUID(), itemId: items[4].id, sku: items[4].sku, itemName: items[4].name, warehouseId: items[4].warehouseId, warehouseName: items[4].warehouseName, type: "DISPATCH", quantityDelta: -28, previousQuantity: 80, newQuantity: 52, reason: "CNC maintenance spares requisition", performedBy: "Neha Sharma", createdAtUtc: minsAgo(240) },
  ];

  const purchaseOrders: PurchaseOrder[] = [
    {
      id: "20000000-0000-0000-0000-000000000001",
      orderNumber: "PO-2026-8842",
      supplierName: "Apex Semiconductor Corp",
      itemId: items[2].id,
      sku: items[2].sku,
      itemName: items[2].name,
      warehouseId: items[2].warehouseId,
      warehouseName: items[2].warehouseName,
      quantityOrdered: 45,
      unitCost: items[2].unitCost,
      totalCost: 45 * items[2].unitCost,
      status: "Dispatched",
      createdAtUtc: minsAgo(600),
      receivedAtUtc: null,
    },
    {
      id: "20000000-0000-0000-0000-000000000002",
      orderNumber: "PO-2026-8845",
      supplierName: "VoltGrid Power Systems",
      itemId: items[6].id,
      sku: items[6].sku,
      itemName: items[6].name,
      warehouseId: items[6].warehouseId,
      warehouseName: items[6].warehouseName,
      quantityOrdered: 60,
      unitCost: items[6].unitCost,
      totalCost: 60 * items[6].unitCost,
      status: "Submitted",
      createdAtUtc: minsAgo(300),
      receivedAtUtc: null,
    },
  ];

  return {
    warehouses,
    items,
    movements,
    purchaseOrders,
    cacheWarm: { inventory: false, warehouses: false },
  };
}

function getStore(): SupplyGridFallbackState {
  if (!globalThis.__supplyGridFallbackStore) {
    globalThis.__supplyGridFallbackStore = createInitialState();
  }
  return globalThis.__supplyGridFallbackStore;
}

export function queryInventory(filters: {
  search?: string | null;
  category?: string | null;
  warehouseId?: string | null;
  status?: string | null;
  lowStockOnly?: boolean;
}): { data: InventoryResponse; cacheHit: boolean } {
  const store = getStore();
  const cacheHit = store.cacheWarm.inventory;
  store.cacheWarm.inventory = true;

  const allDtos = [...store.items]
    .sort((a, b) => new Date(b.updatedAtUtc).getTime() - new Date(a.updatedAtUtc).getTime())
    .map(toDto);

  let filtered = allDtos;

  if (filters.search?.trim()) {
    const q = filters.search.trim().toLowerCase();
    filtered = filtered.filter(
      (i) =>
        i.sku.toLowerCase().includes(q) ||
        i.name.toLowerCase().includes(q) ||
        i.category.toLowerCase().includes(q)
    );
  }

  if (filters.category && filters.category !== "All") {
    const cat = filters.category.trim().toLowerCase();
    filtered = filtered.filter((i) => i.category.toLowerCase() === cat);
  }

  if (filters.warehouseId && filters.warehouseId !== "All") {
    const wh = filters.warehouseId.trim().toLowerCase();
    filtered = filtered.filter((i) => i.warehouseId.toLowerCase() === wh);
  }

  if (filters.status && filters.status !== "All") {
    const st = filters.status.trim().toLowerCase();
    filtered = filtered.filter((i) => i.status.toLowerCase() === st);
  }

  if (filters.lowStockOnly) {
    filtered = filtered.filter((i) => i.status === "Low Stock" || i.status === "Critical");
  }

  const summary: DashboardKpi = {
    totalSkus: allDtos.length,
    totalStockUnits: allDtos.reduce((acc, i) => acc + i.quantity, 0),
    lowStockAlerts: allDtos.filter((i) => i.status === "Low Stock" || i.status === "Critical").length,
    criticalAlerts: allDtos.filter((i) => i.status === "Critical").length,
    activeWarehouses: store.warehouses.filter((w) => w.isActive).length,
    totalInventoryValue: allDtos.reduce((acc, i) => acc + i.quantity * i.unitCost, 0),
  };

  return {
    data: { items: filtered, summary, totalCount: filtered.length },
    cacheHit,
  };
}

export function createInventoryItem(payload: CreateInventoryPayload): {
  item?: InventoryItem;
  error?: string;
  status: number;
} {
  const store = getStore();
  const sku = payload.sku?.trim().toUpperCase();
  const name = payload.name?.trim();

  if (!sku || !name) {
    return { error: "SKU and Name are required.", status: 400 };
  }

  if (payload.quantity < 0 || payload.reorderThreshold < 0 || payload.unitCost < 0) {
    return { error: "Quantity, reorder threshold, and unit cost must be non-negative.", status: 400 };
  }

  const warehouse = store.warehouses.find(
    (w) => w.id.toLowerCase() === payload.warehouseId?.trim().toLowerCase()
  );
  if (!warehouse) {
    return { error: `Warehouse '${payload.warehouseId}' was not found.`, status: 404 };
  }

  if (store.items.some((i) => i.sku.toLowerCase() === sku.toLowerCase())) {
    return { error: `SKU '${sku}' already exists.`, status: 409 };
  }

  const now = new Date().toISOString();
  const newItem: InternalItem = {
    id: crypto.randomUUID(),
    sku,
    name,
    category: payload.category?.trim() || "General",
    warehouseId: warehouse.id,
    warehouseName: warehouse.name,
    quantity: Math.floor(payload.quantity),
    reorderThreshold: Math.floor(payload.reorderThreshold),
    unitCost: Number(payload.unitCost),
    updatedAtUtc: now,
  };

  store.items.unshift(newItem);

  if (newItem.quantity > 0) {
    store.movements.unshift({
      id: crypto.randomUUID(),
      itemId: newItem.id,
      sku: newItem.sku,
      itemName: newItem.name,
      warehouseId: newItem.warehouseId,
      warehouseName: newItem.warehouseName,
      type: "RESTOCK",
      quantityDelta: newItem.quantity,
      previousQuantity: 0,
      newQuantity: newItem.quantity,
      reason: "Initial SKU onboarding stock",
      performedBy: "System Admin",
      createdAtUtc: now,
    });
  }

  store.cacheWarm.inventory = false;
  store.cacheWarm.warehouses = false;

  return { item: toDto(newItem), status: 201 };
}

export function adjustInventoryStock(
  id: string,
  payload: AdjustStockPayload
): { result?: AdjustStockResponse; error?: string; status: number } {
  const store = getStore();
  const item = store.items.find((i) => i.id === id);
  if (!item) {
    return { error: `Inventory item '${id}' was not found.`, status: 404 };
  }

  const qty = Math.floor(payload.quantity);
  if (!Number.isFinite(qty) || qty <= 0) {
    return { error: "Adjustment quantity must be greater than zero.", status: 400 };
  }

  const type = payload.type;
  if (type !== "RESTOCK" && type !== "DISPATCH") {
    return { error: "Type must be either RESTOCK or DISPATCH.", status: 400 };
  }

  const previousQuantity = item.quantity;
  const delta = type === "RESTOCK" ? qty : -qty;
  const newQuantity = previousQuantity + delta;

  if (newQuantity < 0) {
    return {
      error: `Insufficient stock for '${item.sku}'. Available: ${previousQuantity}, Requested dispatch: ${qty}.`,
      status: 409,
    };
  }

  const now = new Date().toISOString();
  item.quantity = newQuantity;
  item.updatedAtUtc = now;

  const movement: StockMovement = {
    id: crypto.randomUUID(),
    itemId: item.id,
    sku: item.sku,
    itemName: item.name,
    warehouseId: item.warehouseId,
    warehouseName: item.warehouseName,
    type,
    quantityDelta: delta,
    previousQuantity,
    newQuantity,
    reason:
      payload.reason?.trim() ||
      (type === "RESTOCK" ? "Manual warehouse restock" : "Manual order dispatch"),
    performedBy: payload.performedBy?.trim() || "Operations Lead",
    createdAtUtc: now,
  };

  store.movements.unshift(movement);
  store.cacheWarm.inventory = false;
  store.cacheWarm.warehouses = false;

  return {
    result: { item: toDto(item), movement },
    status: 200,
  };
}

export function getWarehouseSummaries(): { data: WarehouseSummary[]; cacheHit: boolean } {
  const store = getStore();
  const cacheHit = store.cacheWarm.warehouses;
  store.cacheWarm.warehouses = true;

  const data: WarehouseSummary[] = store.warehouses.map((w) => {
    const whItems = store.items.filter((i) => i.warehouseId === w.id).map(toDto);
    const totalUnits = whItems.reduce((sum, i) => sum + i.quantity, 0);
    const utilizationPercent =
      w.capacityUnits <= 0 ? 0 : Math.min(100, Math.round((totalUnits / w.capacityUnits) * 1000) / 10);

    return {
      id: w.id,
      code: w.code,
      name: w.name,
      region: w.region,
      capacityUnits: w.capacityUnits,
      totalSkus: whItems.length,
      totalUnits,
      utilizationPercent,
      lowStockAlerts: whItems.filter((i) => i.status === "Low Stock").length,
      criticalAlerts: whItems.filter((i) => i.status === "Critical").length,
      isActive: w.isActive,
    };
  });

  return { data, cacheHit };
}

export function getMovements(filters: {
  warehouseId?: string | null;
  type?: string | null;
  limit?: number;
}): StockMovement[] {
  const store = getStore();
  let list = [...store.movements];

  if (filters.warehouseId && filters.warehouseId !== "All") {
    list = list.filter(
      (m) => m.warehouseId.toLowerCase() === filters.warehouseId!.trim().toLowerCase()
    );
  }

  if (filters.type && filters.type !== "All") {
    list = list.filter((m) => m.type.toLowerCase() === filters.type!.trim().toLowerCase());
  }

  const limit = Math.min(100, Math.max(1, filters.limit ?? 25));
  return list
    .sort((a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime())
    .slice(0, limit);
}

export function getPurchaseOrders(status?: string | null): PurchaseOrder[] {
  const store = getStore();
  let list = [...store.purchaseOrders];

  if (status && status !== "All") {
    list = list.filter((po) => po.status.toLowerCase() === status.trim().toLowerCase());
  }

  return list.sort(
    (a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime()
  );
}

export function createPurchaseOrder(payload: CreatePurchaseOrderPayload): {
  order?: PurchaseOrder;
  error?: string;
  status: number;
} {
  const store = getStore();
  const qty = Math.floor(payload.quantityOrdered);

  if (!Number.isFinite(qty) || qty <= 0) {
    return { error: "QuantityOrdered must be greater than zero.", status: 400 };
  }

  const item = store.items.find((i) => i.id === payload.itemId);
  if (!item) {
    return { error: `Inventory item '${payload.itemId}' was not found.`, status: 404 };
  }

  const now = new Date();
  const datePart = now.toISOString().slice(0, 10).replace(/-/g, "");
  const randPart = Math.floor(1000 + Math.random() * 9000);

  const order: PurchaseOrder = {
    id: crypto.randomUUID(),
    orderNumber: `PO-${datePart}-${randPart}`,
    supplierName: payload.supplierName?.trim() || "Apex Industrial Supply",
    itemId: item.id,
    sku: item.sku,
    itemName: item.name,
    warehouseId: item.warehouseId,
    warehouseName: item.warehouseName,
    quantityOrdered: qty,
    unitCost: item.unitCost,
    totalCost: qty * item.unitCost,
    status: "Draft",
    createdAtUtc: now.toISOString(),
    receivedAtUtc: null,
  };

  store.purchaseOrders.unshift(order);
  return { order, status: 201 };
}

const ALLOWED_PO_TRANSITIONS: Record<PurchaseOrderStatus, PurchaseOrderStatus[]> = {
  Draft: ["Submitted", "Cancelled"],
  Submitted: ["Dispatched", "Cancelled"],
  Dispatched: ["Received", "Cancelled"],
  Received: [],
  Cancelled: [],
};

export function updatePurchaseOrderStatus(
  id: string,
  nextStatus: PurchaseOrderStatus
): { order?: PurchaseOrder; error?: string; status: number } {
  const store = getStore();
  const po = store.purchaseOrders.find((p) => p.id === id);
  if (!po) {
    return { error: `Purchase order '${id}' was not found.`, status: 404 };
  }

  const allowed = ALLOWED_PO_TRANSITIONS[po.status] ?? [];
  if (!allowed.includes(nextStatus)) {
    return {
      error: `Cannot transition purchase order from '${po.status}' to '${nextStatus}'.`,
      status: 409,
    };
  }

  po.status = nextStatus;

  if (nextStatus === "Received") {
    const nowIso = new Date().toISOString();
    po.receivedAtUtc = nowIso;

    const item = store.items.find((i) => i.id === po.itemId);
    if (item) {
      const previousQuantity = item.quantity;
      item.quantity += po.quantityOrdered;
      item.updatedAtUtc = nowIso;

      store.movements.unshift({
        id: crypto.randomUUID(),
        itemId: item.id,
        sku: item.sku,
        itemName: item.name,
        warehouseId: item.warehouseId,
        warehouseName: item.warehouseName,
        type: "RESTOCK",
        quantityDelta: po.quantityOrdered,
        previousQuantity,
        newQuantity: item.quantity,
        reason: `Received Purchase Order ${po.orderNumber} (${po.supplierName})`,
        performedBy: "PO Receiving Desk",
        createdAtUtc: nowIso,
      });

      store.cacheWarm.inventory = false;
      store.cacheWarm.warehouses = false;
    }
  }

  return { order: po, status: 200 };
}
