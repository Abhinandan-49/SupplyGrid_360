export type StockStatus = "In Stock" | "Low Stock" | "Critical";
export type MovementType = "RESTOCK" | "DISPATCH";

export interface InventoryItem {
  id: string;
  sku: string;
  name: string;
  category: string;
  warehouseId: string;
  warehouseName: string;
  quantity: number;
  reorderThreshold: number;
  unitCost: number;
  status: StockStatus;
  updatedAtUtc: string;
}

export interface DashboardKpi {
  totalSkus: number;
  totalStockUnits: number;
  lowStockAlerts: number;
  criticalAlerts: number;
  activeWarehouses: number;
  totalInventoryValue: number;
}

export interface InventoryResponse {
  items: InventoryItem[];
  summary: DashboardKpi;
  totalCount: number;
}

export interface WarehouseSummary {
  id: string;
  code: string;
  name: string;
  region: string;
  capacityUnits: number;
  totalSkus: number;
  totalUnits: number;
  utilizationPercent: number;
  lowStockAlerts: number;
  criticalAlerts: number;
  isActive: boolean;
}

export interface StockMovement {
  id: string;
  itemId: string;
  sku: string;
  itemName: string;
  warehouseId: string;
  warehouseName: string;
  type: MovementType;
  quantityDelta: number;
  previousQuantity: number;
  newQuantity: number;
  reason: string;
  performedBy: string;
  createdAtUtc: string;
}

export interface CreateInventoryPayload {
  sku: string;
  name: string;
  category: string;
  warehouseId: string;
  quantity: number;
  reorderThreshold: number;
  unitCost: number;
}

export interface AdjustStockPayload {
  type: MovementType;
  quantity: number;
  reason?: string;
  performedBy?: string;
}

export interface AdjustStockResponse {
  item: InventoryItem;
  movement: StockMovement;
}

export type PurchaseOrderStatus =
  | "Draft"
  | "Submitted"
  | "Dispatched"
  | "Received"
  | "Cancelled";

export interface PurchaseOrder {
  id: string;
  orderNumber: string;
  supplierName: string;
  itemId: string;
  sku: string;
  itemName: string;
  warehouseId: string;
  warehouseName: string;
  quantityOrdered: number;
  unitCost: number;
  totalCost: number;
  status: PurchaseOrderStatus;
  createdAtUtc: string;
  receivedAtUtc?: string | null;
}

export interface CreatePurchaseOrderPayload {
  itemId: string;
  supplierName: string;
  quantityOrdered: number;
}

export interface UpdatePurchaseOrderStatusPayload {
  status: PurchaseOrderStatus;
}
