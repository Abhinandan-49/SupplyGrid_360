"use client";

import { useState } from "react";
import { AlertTriangle, BarChart3, CheckCircle2, ShoppingCart } from "lucide-react";
import type { CreatePurchaseOrderPayload, InventoryItem } from "@/types/inventory";

interface AnalyticsPanelProps {
  items: InventoryItem[];
  onRaiseReorderPo: (payload: CreatePurchaseOrderPayload) => Promise<void>;
}

export function AnalyticsPanel({ items, onRaiseReorderPo }: AnalyticsPanelProps) {
  const [raisingId, setRaisingId] = useState<string | null>(null);

  const reorderQueue = items
    .filter((i) => i.status === "Critical" || i.status === "Low Stock")
    .sort((a, b) => a.quantity - b.quantity);

  const categoryMap = new Map<
    string,
    { category: string; skus: number; units: number; value: number }
  >();

  for (const item of items) {
    const existing = categoryMap.get(item.category) ?? {
      category: item.category,
      skus: 0,
      units: 0,
      value: 0,
    };
    existing.skus += 1;
    existing.units += item.quantity;
    existing.value += item.quantity * item.unitCost;
    categoryMap.set(item.category, existing);
  }

  const categories = [...categoryMap.values()].sort((a, b) => b.value - a.value);
  const maxCategoryValue = Math.max(1, ...categories.map((c) => c.value));

  const inStockCount = items.filter((i) => i.status === "In Stock").length;
  const lowCount = items.filter((i) => i.status === "Low Stock").length;
  const criticalCount = items.filter((i) => i.status === "Critical").length;
  const totalCount = Math.max(1, items.length);

  async function handleRaisePo(item: InventoryItem, suggestedQty: number) {
    setRaisingId(item.id);
    try {
      await onRaiseReorderPo({
        itemId: item.id,
        supplierName: "Apex Semiconductor Corp",
        quantityOrdered: suggestedQty,
      });
    } finally {
      setRaisingId(null);
    }
  }

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <section className="rounded-xl border border-stone-200/90 bg-white p-5 shadow-sm lg:col-span-7">
          <div className="flex items-center justify-between border-b border-stone-100 pb-4">
            <div className="flex items-center gap-2">
              <BarChart3 className="h-4 w-4 text-orange-600" />
              <h2 className="text-sm font-semibold text-stone-900">
                Inventory Valuation by Category
              </h2>
            </div>
            <span className="text-xs text-stone-500">Live aggregation</span>
          </div>

          <div className="mt-4 space-y-4">
            {categories.map((cat) => {
              const pct = Math.round((cat.value / maxCategoryValue) * 100);
              return (
                <div key={cat.category}>
                  <div className="flex items-center justify-between text-xs">
                    <span className="font-semibold text-stone-800">
                      {cat.category}{" "}
                      <span className="font-normal text-stone-400">
                        ({cat.skus} {cat.skus === 1 ? "SKU" : "SKUs"} · {cat.units.toLocaleString()} units)
                      </span>
                    </span>
                    <span className="font-semibold text-stone-900 tabular-nums">
                      ${cat.value.toLocaleString(undefined, { maximumFractionDigits: 0 })}
                    </span>
                  </div>
                  <div className="mt-1.5 h-2 w-full overflow-hidden rounded-full bg-stone-100">
                    <div
                      className="h-full rounded-full bg-orange-500 transition-all"
                      style={{ width: `${pct}%` }}
                    />
                  </div>
                </div>
              );
            })}
          </div>
        </section>

        <section className="rounded-xl border border-stone-200/90 bg-white p-5 shadow-sm lg:col-span-5">
          <h2 className="border-b border-stone-100 pb-4 text-sm font-semibold text-stone-900">
            Network Stock Health
          </h2>

          <div className="mt-5 flex h-4 w-full overflow-hidden rounded-full bg-stone-100">
            <div
              className="bg-emerald-500 transition-all"
              style={{ width: `${(inStockCount / totalCount) * 100}%` }}
              title={`In Stock: ${inStockCount}`}
            />
            <div
              className="bg-amber-500 transition-all"
              style={{ width: `${(lowCount / totalCount) * 100}%` }}
              title={`Low Stock: ${lowCount}`}
            />
            <div
              className="bg-rose-500 transition-all"
              style={{ width: `${(criticalCount / totalCount) * 100}%` }}
              title={`Critical: ${criticalCount}`}
            />
          </div>

          <div className="mt-5 space-y-3">
            <div className="flex items-center justify-between rounded-lg bg-emerald-50/70 px-3.5 py-2.5 text-xs">
              <span className="flex items-center gap-2 font-semibold text-emerald-800">
                <span className="h-2.5 w-2.5 rounded-full bg-emerald-500" />
                In Stock (Above Threshold)
              </span>
              <span className="font-bold text-emerald-900 tabular-nums">
                {inStockCount} SKUs ({Math.round((inStockCount / totalCount) * 100)}%)
              </span>
            </div>

            <div className="flex items-center justify-between rounded-lg bg-amber-50/70 px-3.5 py-2.5 text-xs">
              <span className="flex items-center gap-2 font-semibold text-amber-800">
                <span className="h-2.5 w-2.5 rounded-full bg-amber-500" />
                Low Stock (At/Below Threshold)
              </span>
              <span className="font-bold text-amber-900 tabular-nums">
                {lowCount} SKUs ({Math.round((lowCount / totalCount) * 100)}%)
              </span>
            </div>

            <div className="flex items-center justify-between rounded-lg bg-rose-50/70 px-3.5 py-2.5 text-xs">
              <span className="flex items-center gap-2 font-semibold text-rose-800">
                <span className="h-2.5 w-2.5 rounded-full bg-rose-500" />
                Critical (Urgent Replenishment)
              </span>
              <span className="font-bold text-rose-900 tabular-nums">
                {criticalCount} SKUs ({Math.round((criticalCount / totalCount) * 100)}%)
              </span>
            </div>
          </div>
        </section>
      </div>

      <section className="rounded-xl border border-stone-200/90 bg-white shadow-sm">
        <div className="flex items-center justify-between border-b border-stone-100 px-5 py-4">
          <div className="flex items-center gap-2">
            <AlertTriangle className="h-4 w-4 text-amber-600" />
            <div>
              <h2 className="text-sm font-semibold text-stone-900">
                Automated Reorder Recommendations
              </h2>
              <p className="text-xs text-stone-500">
                SKUs at or below reorder threshold with calculated replenishment quantities.
              </p>
            </div>
          </div>
          <span className="rounded-full bg-amber-50 px-2.5 py-1 text-xs font-semibold text-amber-800 ring-1 ring-amber-200">
            {reorderQueue.length} action{reorderQueue.length === 1 ? "" : "s"} needed
          </span>
        </div>

        {reorderQueue.length === 0 ? (
          <div className="flex items-center justify-center gap-2 px-5 py-10 text-sm text-emerald-700">
            <CheckCircle2 className="h-5 w-5 text-emerald-600" />
            All warehouse SKUs are currently above their reorder thresholds.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-stone-200 text-left text-sm">
              <thead className="bg-[#FBF8F3] text-xs font-semibold uppercase tracking-wider text-stone-500">
                <tr>
                  <th className="px-5 py-3">SKU &amp; Item</th>
                  <th className="px-4 py-3">Warehouse</th>
                  <th className="px-4 py-3 text-right">On Hand / Min</th>
                  <th className="px-4 py-3 text-right">Suggested Order</th>
                  <th className="px-4 py-3 text-right">Est. PO Cost</th>
                  <th className="px-5 py-3 text-right">1-Click Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-stone-100 bg-white">
                {reorderQueue.map((item) => {
                  const suggestedQty = Math.max(
                    item.reorderThreshold * 2 - item.quantity,
                    item.reorderThreshold
                  );
                  const estCost = suggestedQty * item.unitCost;
                  return (
                    <tr key={item.id} className="hover:bg-amber-50/40">
                      <td className="px-5 py-3.5">
                        <span className="font-mono text-xs font-semibold text-stone-800">
                          {item.sku}
                        </span>
                        <p className="text-xs font-medium text-stone-900">{item.name}</p>
                      </td>
                      <td className="px-4 py-3.5 text-xs text-stone-600">
                        {item.warehouseName}
                      </td>
                      <td className="px-4 py-3.5 text-right text-xs font-semibold tabular-nums text-rose-600">
                        {item.quantity} / {item.reorderThreshold}
                      </td>
                      <td className="px-4 py-3.5 text-right text-xs font-bold tabular-nums text-orange-700">
                        +{suggestedQty} units
                      </td>
                      <td className="px-4 py-3.5 text-right text-xs font-semibold tabular-nums text-stone-800">
                        ${estCost.toLocaleString(undefined, { minimumFractionDigits: 2 })}
                      </td>
                      <td className="px-5 py-3.5 text-right">
                        <button
                          type="button"
                          disabled={raisingId === item.id}
                          onClick={() => void handleRaisePo(item, suggestedQty)}
                          className="inline-flex items-center gap-1.5 rounded-lg bg-orange-600 px-3 py-1.5 text-xs font-semibold text-white shadow-sm hover:bg-orange-700 disabled:opacity-50"
                        >
                          <ShoppingCart className="h-3.5 w-3.5" />
                          {raisingId === item.id ? "Creating PO..." : "Raise PO"}
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
