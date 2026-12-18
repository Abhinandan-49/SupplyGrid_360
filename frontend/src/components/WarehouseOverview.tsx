"use client";

import { AlertCircle, MapPin, Warehouse } from "lucide-react";
import type { WarehouseSummary } from "@/types/inventory";

interface WarehouseOverviewProps {
  warehouses: WarehouseSummary[];
  selectedWarehouseId: string;
  onSelectWarehouse: (warehouseId: string) => void;
}

export function WarehouseOverview({
  warehouses,
  selectedWarehouseId,
  onSelectWarehouse,
}: WarehouseOverviewProps) {
  return (
    <section className="rounded-xl border border-stone-200/90 bg-white shadow-sm">
      <div className="flex items-center justify-between border-b border-stone-100 px-5 py-4">
        <div className="flex items-center gap-2">
          <Warehouse className="h-4 w-4 text-orange-600" />
          <h2 className="text-sm font-semibold text-stone-900">Warehouse Overview</h2>
        </div>
        {selectedWarehouseId !== "All" && (
          <button
            type="button"
            onClick={() => onSelectWarehouse("All")}
            className="text-xs font-medium text-orange-600 hover:text-orange-700"
          >
            Show all
          </button>
        )}
      </div>

      <div className="divide-y divide-stone-100">
        {warehouses.map((wh) => {
          const isSelected = selectedWarehouseId === wh.id;
          const totalAlerts = wh.lowStockAlerts + wh.criticalAlerts;

          return (
            <button
              key={wh.id}
              type="button"
              onClick={() => onSelectWarehouse(isSelected ? "All" : wh.id)}
              className={`w-full px-5 py-4 text-left transition-colors hover:bg-amber-50/40 ${
                isSelected ? "bg-orange-50/70" : ""
              }`}
            >
              <div className="flex items-start justify-between gap-2">
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-mono text-xs font-semibold text-orange-700">
                      {wh.code}
                    </span>
                    <span className="inline-flex items-center gap-1 text-[11px] text-stone-500">
                      <MapPin className="h-3 w-3" />
                      {wh.region}
                    </span>
                  </div>
                  <p className="mt-0.5 text-sm font-medium text-stone-900">{wh.name}</p>
                </div>

                {totalAlerts > 0 ? (
                  <span className="inline-flex items-center gap-1 rounded-full bg-rose-50 px-2 py-0.5 text-[11px] font-semibold text-rose-700 ring-1 ring-rose-200">
                    <AlertCircle className="h-3 w-3" />
                    {totalAlerts} {totalAlerts === 1 ? "alert" : "alerts"}
                  </span>
                ) : (
                  <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] font-semibold text-emerald-700 ring-1 ring-emerald-200">
                    Healthy
                  </span>
                )}
              </div>

              <div className="mt-3">
                <div className="flex items-center justify-between text-xs text-stone-500">
                  <span>
                    <strong className="font-semibold text-stone-700 tabular-nums">
                      {wh.totalSkus}
                    </strong>{" "}
                    SKUs ·{" "}
                    <strong className="font-semibold text-stone-700 tabular-nums">
                      {wh.totalUnits.toLocaleString()}
                    </strong>{" "}
                    / {wh.capacityUnits.toLocaleString()} units
                  </span>
                  <span className="font-semibold text-stone-700 tabular-nums">
                    {wh.utilizationPercent}%
                  </span>
                </div>
                <div className="mt-1.5 h-1.5 w-full overflow-hidden rounded-full bg-stone-100">
                  <div
                    className={`h-full rounded-full transition-all ${
                      wh.utilizationPercent > 85
                        ? "bg-amber-500"
                        : "bg-orange-500"
                    }`}
                    style={{ width: `${Math.min(100, wh.utilizationPercent)}%` }}
                  />
                </div>
              </div>
            </button>
          );
        })}
      </div>
    </section>
  );
}
