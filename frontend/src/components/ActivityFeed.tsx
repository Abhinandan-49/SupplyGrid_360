"use client";

import { Activity, ArrowDownRight, ArrowUpRight, Download } from "lucide-react";
import { exportMovementsCsv } from "@/lib/csv";
import type { StockMovement } from "@/types/inventory";

interface ActivityFeedProps {
  movements: StockMovement[];
}

function formatRelativeTime(isoDate: string): string {
  const diffMs = Date.now() - new Date(isoDate).getTime();
  const mins = Math.max(0, Math.floor(diffMs / 60_000));
  if (mins < 1) return "Just now";
  if (mins < 60) return `${mins}m ago`;
  const hours = Math.floor(mins / 60);
  if (hours < 24) return `${hours}h ago`;
  const days = Math.floor(hours / 24);
  return `${days}d ago`;
}

export function ActivityFeed({ movements }: ActivityFeedProps) {
  return (
    <section className="rounded-xl border border-stone-200/90 bg-white shadow-sm">
      <div className="flex items-center justify-between border-b border-stone-100 px-5 py-4">
        <div className="flex items-center gap-2">
          <Activity className="h-4 w-4 text-orange-600" />
          <h2 className="text-sm font-semibold text-stone-900">Recent Stock Movements</h2>
        </div>
        <div className="flex items-center gap-2">
          <span className="text-xs text-stone-500">{movements.length} events</span>
          <button
            type="button"
            onClick={() => exportMovementsCsv(movements)}
            disabled={movements.length === 0}
            title="Export movements CSV"
            className="rounded-md border border-stone-200 bg-white p-1 text-stone-600 hover:bg-amber-50 disabled:opacity-40"
          >
            <Download className="h-3.5 w-3.5" />
          </button>
        </div>
      </div>

      <div className="max-h-[420px] divide-y divide-stone-100 overflow-y-auto">
        {movements.length === 0 ? (
          <p className="px-5 py-8 text-center text-sm text-stone-500">
            No stock movements recorded yet.
          </p>
        ) : (
          movements.map((mv) => {
            const isRestock = mv.type === "RESTOCK";
            return (
              <div key={mv.id} className="flex items-start gap-3 px-5 py-3.5">
                <div
                  className={`mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg ${
                    isRestock
                      ? "bg-emerald-50 text-emerald-600 ring-1 ring-emerald-200"
                      : "bg-rose-50 text-rose-600 ring-1 ring-rose-200"
                  }`}
                >
                  {isRestock ? (
                    <ArrowUpRight className="h-4 w-4" />
                  ) : (
                    <ArrowDownRight className="h-4 w-4" />
                  )}
                </div>

                <div className="min-w-0 flex-1">
                  <div className="flex items-center justify-between gap-2">
                    <span className="truncate font-mono text-xs font-semibold text-stone-800">
                      {mv.sku}
                    </span>
                    <span
                      className={`shrink-0 text-xs font-bold tabular-nums ${
                        isRestock ? "text-emerald-600" : "text-rose-600"
                      }`}
                    >
                      {mv.quantityDelta > 0 ? `+${mv.quantityDelta}` : mv.quantityDelta} units
                    </span>
                  </div>
                  <p className="mt-0.5 truncate text-xs font-medium text-stone-700">
                    {mv.itemName}
                  </p>
                  <p className="mt-0.5 line-clamp-1 text-[11px] text-stone-500">
                    {mv.reason}
                  </p>
                  <div className="mt-1 flex items-center justify-between text-[11px] text-stone-400">
                    <span>
                      {mv.warehouseName} · {mv.performedBy}
                    </span>
                    <span className="tabular-nums">{formatRelativeTime(mv.createdAtUtc)}</span>
                  </div>
                </div>
              </div>
            );
          })
        )}
      </div>
    </section>
  );
}
