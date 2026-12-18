"use client";

import { Download, Minus, Plus, Search } from "lucide-react";
import { exportInventoryCsv } from "@/lib/csv";
import type { InventoryItem, MovementType, StockStatus, WarehouseSummary } from "@/types/inventory";

interface InventoryTableProps {
  items: InventoryItem[];
  warehouses: WarehouseSummary[];
  search: string;
  selectedWarehouseId: string;
  selectedStatus: string;
  loading: boolean;
  onSearchChange: (value: string) => void;
  onWarehouseChange: (value: string) => void;
  onStatusChange: (value: string) => void;
  onOpenAdjust: (item: InventoryItem, mode: MovementType) => void;
}

const STATUS_FILTERS: Array<"All" | StockStatus> = [
  "All",
  "In Stock",
  "Low Stock",
  "Critical",
];

function StatusBadge({ status }: { status: StockStatus }) {
  const styles =
    status === "In Stock"
      ? "bg-emerald-50 text-emerald-700 ring-emerald-200"
      : status === "Low Stock"
        ? "bg-amber-50 text-amber-800 ring-amber-200"
        : "bg-rose-50 text-rose-700 ring-rose-200";

  const dot =
    status === "In Stock"
      ? "bg-emerald-500"
      : status === "Low Stock"
        ? "bg-amber-500"
        : "bg-rose-500";

  return (
    <span
      className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ${styles}`}
    >
      <span className={`h-1.5 w-1.5 rounded-full ${dot}`} />
      {status}
    </span>
  );
}

export function InventoryTable({
  items,
  warehouses,
  search,
  selectedWarehouseId,
  selectedStatus,
  loading,
  onSearchChange,
  onWarehouseChange,
  onStatusChange,
  onOpenAdjust,
}: InventoryTableProps) {
  return (
    <section className="rounded-xl border border-stone-200/90 bg-white shadow-sm">
      <div className="space-y-4 border-b border-stone-100 p-5">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 className="text-base font-semibold text-stone-900">
              Live Warehouse Inventory
            </h2>
            <p className="text-xs text-stone-500">
              Showing <strong className="text-stone-700 tabular-nums">{items.length}</strong>{" "}
              {items.length === 1 ? "SKU" : "SKUs"} across fulfillment hubs
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-1.5">
            {STATUS_FILTERS.map((status) => {
              const active = selectedStatus === status;
              return (
                <button
                  key={status}
                  type="button"
                  onClick={() => onStatusChange(status)}
                  className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
                    active
                      ? "bg-orange-600 text-white shadow-sm"
                      : "bg-stone-100 text-stone-600 hover:bg-amber-50 hover:text-stone-900"
                  }`}
                >
                  {status}
                </button>
              );
            })}
            <button
              type="button"
              onClick={() => exportInventoryCsv(items)}
              disabled={items.length === 0}
              className="ml-1 inline-flex items-center gap-1.5 rounded-lg border border-stone-300 bg-white px-3 py-1.5 text-xs font-semibold text-stone-700 hover:bg-amber-50/60 disabled:opacity-40"
            >
              <Download className="h-3.5 w-3.5" />
              Export CSV
            </button>
          </div>
        </div>

        <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
          <div className="relative sm:col-span-2">
            <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-stone-400" />
            <input
              type="search"
              placeholder="Search by SKU, item name, or category..."
              value={search}
              onChange={(e) => onSearchChange(e.target.value)}
              className="w-full rounded-lg border border-stone-300 bg-[#FBF9F6] py-2 pl-9 pr-3 text-sm text-stone-900 placeholder:text-stone-400 focus:border-orange-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-orange-500/20"
            />
          </div>

          <select
            aria-label="Filter by warehouse"
            value={selectedWarehouseId}
            onChange={(e) => onWarehouseChange(e.target.value)}
            className="rounded-lg border border-stone-300 bg-[#FBF9F6] px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-orange-500/20"
          >
            <option value="All">All Warehouses</option>
            {warehouses.map((wh) => (
              <option key={wh.id} value={wh.id}>
                {wh.code} — {wh.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="overflow-x-auto">
        <table className="min-w-full divide-y divide-stone-200 text-left text-sm">
          <thead className="bg-[#FBF8F3] text-xs font-semibold uppercase tracking-wider text-stone-500">
            <tr>
              <th className="px-5 py-3.5">SKU &amp; Product</th>
              <th className="px-4 py-3.5">Warehouse</th>
              <th className="px-4 py-3.5 text-right">Stock / Threshold</th>
              <th className="px-4 py-3.5 text-right">Unit Cost</th>
              <th className="px-4 py-3.5">Status</th>
              <th className="px-5 py-3.5 text-right">Quick Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-stone-100 bg-white">
            {loading && items.length === 0 ? (
              <tr>
                <td colSpan={6} className="px-5 py-12 text-center text-sm text-stone-500">
                  Loading warehouse inventory...
                </td>
              </tr>
            ) : items.length === 0 ? (
              <tr>
                <td colSpan={6} className="px-5 py-12 text-center text-sm text-stone-500">
                  No inventory items match the current filters.
                </td>
              </tr>
            ) : (
              items.map((item) => {
                const ratio =
                  item.reorderThreshold <= 0
                    ? 100
                    : Math.min(100, Math.round((item.quantity / (item.reorderThreshold * 2)) * 100));

                return (
                  <tr
                    key={item.id}
                    className="transition-colors hover:bg-amber-50/40"
                  >
                    <td className="px-5 py-4">
                      <div className="flex items-center gap-2">
                        <span className="rounded bg-stone-100 px-1.5 py-0.5 font-mono text-xs font-semibold text-stone-800">
                          {item.sku}
                        </span>
                        <span className="rounded bg-orange-50 px-2 py-0.5 text-[11px] font-medium text-orange-700">
                          {item.category}
                        </span>
                      </div>
                      <p className="mt-1 font-medium text-stone-900">{item.name}</p>
                    </td>

                    <td className="px-4 py-4 text-xs text-stone-600">
                      <p className="font-medium text-stone-800">{item.warehouseName}</p>
                      <p className="font-mono text-[11px] text-stone-400">
                        {item.warehouseId.toUpperCase()}
                      </p>
                    </td>

                    <td className="px-4 py-4 text-right">
                      <div className="font-semibold text-stone-900 tabular-nums">
                        {item.quantity.toLocaleString()}{" "}
                        <span className="text-xs font-normal text-stone-400">
                          / min {item.reorderThreshold}
                        </span>
                      </div>
                      <div className="ml-auto mt-1.5 h-1.5 w-24 overflow-hidden rounded-full bg-stone-100">
                        <div
                          className={`h-full rounded-full ${
                            item.status === "In Stock"
                              ? "bg-emerald-500"
                              : item.status === "Low Stock"
                                ? "bg-amber-500"
                                : "bg-rose-500"
                          }`}
                          style={{ width: `${ratio}%` }}
                        />
                      </div>
                    </td>

                    <td className="px-4 py-4 text-right font-medium text-stone-700 tabular-nums">
                      ${item.unitCost.toFixed(2)}
                    </td>

                    <td className="px-4 py-4">
                      <StatusBadge status={item.status} />
                    </td>

                    <td className="px-5 py-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => onOpenAdjust(item, "RESTOCK")}
                          className="inline-flex items-center gap-1 rounded-lg border border-emerald-200 bg-emerald-50 px-2.5 py-1.5 text-xs font-semibold text-emerald-700 transition-colors hover:bg-emerald-100"
                        >
                          <Plus className="h-3.5 w-3.5" />
                          Restock
                        </button>
                        <button
                          type="button"
                          disabled={item.quantity <= 0}
                          onClick={() => onOpenAdjust(item, "DISPATCH")}
                          className="inline-flex items-center gap-1 rounded-lg border border-rose-200 bg-rose-50 px-2.5 py-1.5 text-xs font-semibold text-rose-700 transition-colors hover:bg-rose-100 disabled:cursor-not-allowed disabled:opacity-40"
                        >
                          <Minus className="h-3.5 w-3.5" />
                          Dispatch
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}
