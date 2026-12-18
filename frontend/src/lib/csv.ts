import type { InventoryItem, StockMovement } from "@/types/inventory";

function escapeCsv(value: string | number): string {
  const str = String(value);
  if (str.includes(",") || str.includes('"') || str.includes("\n")) {
    return `"${str.replace(/"/g, '""')}"`;
  }
  return str;
}

function downloadCsv(filename: string, headers: string[], rows: Array<Array<string | number>>) {
  const lines = [
    headers.map(escapeCsv).join(","),
    ...rows.map((row) => row.map(escapeCsv).join(",")),
  ];
  const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.setAttribute("download", filename);
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  URL.revokeObjectURL(url);
}

export function exportInventoryCsv(items: InventoryItem[]) {
  const dateStamp = new Date().toISOString().slice(0, 10);
  downloadCsv(
    `SupplyGrid360_Inventory_${dateStamp}.csv`,
    [
      "SKU",
      "Name",
      "Category",
      "Warehouse Code",
      "Warehouse Name",
      "Quantity",
      "Reorder Threshold",
      "Unit Cost (USD)",
      "Total Value (USD)",
      "Status",
      "Updated At (UTC)",
    ],
    items.map((item) => [
      item.sku,
      item.name,
      item.category,
      item.warehouseId.toUpperCase(),
      item.warehouseName,
      item.quantity,
      item.reorderThreshold,
      item.unitCost.toFixed(2),
      (item.quantity * item.unitCost).toFixed(2),
      item.status,
      item.updatedAtUtc,
    ])
  );
}

export function exportMovementsCsv(movements: StockMovement[]) {
  const dateStamp = new Date().toISOString().slice(0, 10);
  downloadCsv(
    `SupplyGrid360_Movements_${dateStamp}.csv`,
    [
      "Timestamp (UTC)",
      "Type",
      "SKU",
      "Item Name",
      "Warehouse",
      "Delta",
      "Previous Qty",
      "New Qty",
      "Reason",
      "Performed By",
    ],
    movements.map((m) => [
      m.createdAtUtc,
      m.type,
      m.sku,
      m.itemName,
      m.warehouseName,
      m.quantityDelta,
      m.previousQuantity,
      m.newQuantity,
      m.reason,
      m.performedBy,
    ])
  );
}
