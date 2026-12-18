"use client";

import { useState } from "react";
import { AlertTriangle, Boxes, Building2, Info, Package, X } from "lucide-react";
import type { DashboardKpi } from "@/types/inventory";

interface KpiCardsProps {
  summary: DashboardKpi;
  loading: boolean;
  onFilterLowStock?: () => void;
}

type KpiKey = "totalSkus" | "totalUnits" | "lowStock" | "warehouses";

export function KpiCards({ summary, loading, onFilterLowStock }: KpiCardsProps) {
  const [selectedKey, setSelectedKey] = useState<KpiKey | null>(null);

  const formattedValue = new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: "USD",
    maximumFractionDigits: 0,
  }).format(summary.totalInventoryValue);

  const avgUnitsPerSku =
    summary.totalSkus > 0
      ? Math.round(summary.totalStockUnits / summary.totalSkus).toLocaleString()
      : "0";

  const cards: Array<{
    key: KpiKey;
    label: string;
    value: string;
    subtext: string;
    icon: typeof Package;
    accent: string;
    description: string;
    calculation: string;
    highlights: Array<{ label: string; value: string }>;
  }> = [
    {
      key: "totalSkus",
      label: "Total SKUs",
      value: summary.totalSkus.toLocaleString(),
      subtext: `${formattedValue} total valuation`,
      icon: Package,
      accent: "bg-orange-50 text-orange-600 ring-orange-200/70",
      description:
        "Counts every unique Stock Keeping Unit (SKU) actively tracked across the SupplyGrid 360 fulfillment network, along with total on-hand inventory valuation.",
      calculation: "Total Valuation = Σ (SKU On-Hand Quantity × Unit Cost)",
      highlights: [
        { label: "Active Catalog SKUs", value: summary.totalSkus.toLocaleString() },
        { label: "Network Valuation", value: formattedValue },
      ],
    },
    {
      key: "totalUnits",
      label: "Total Stock Units",
      value: summary.totalStockUnits.toLocaleString(),
      subtext: "On-hand across network",
      icon: Boxes,
      accent: "bg-emerald-50 text-emerald-600 ring-emerald-200/70",
      description:
        "Represents the aggregate physical unit count currently on-hand across all active regional warehouses. Updates immediately on Restock, Dispatch, or PO Receipt.",
      calculation: "Total Stock Units = Σ (Quantity On Hand across all warehouses)",
      highlights: [
        { label: "Total Physical Units", value: summary.totalStockUnits.toLocaleString() },
        { label: "Avg Units per SKU", value: avgUnitsPerSku },
      ],
    },
    {
      key: "lowStock",
      label: "Low-Stock Alerts",
      value: summary.lowStockAlerts.toLocaleString(),
      subtext:
        summary.criticalAlerts > 0
          ? `${summary.criticalAlerts} critical require immediate restock`
          : "All thresholds monitored",
      icon: AlertTriangle,
      accent:
        summary.criticalAlerts > 0
          ? "bg-rose-50 text-rose-600 ring-rose-200/70"
          : "bg-amber-50 text-amber-600 ring-amber-200/70",
      description:
        "Tracks SKUs whose on-hand stock has dropped to or below their configured Reorder Threshold. Critical alerts indicate stock at or below 50% of threshold (or 0 units).",
      calculation:
        "Low Stock: Qty ≤ Threshold | Critical: Qty = 0 or Qty ≤ floor(Threshold / 2)",
      highlights: [
        { label: "Total Alerts", value: summary.lowStockAlerts.toLocaleString() },
        { label: "Critical Alerts", value: summary.criticalAlerts.toLocaleString() },
      ],
    },
    {
      key: "warehouses",
      label: "Active Warehouses",
      value: summary.activeWarehouses.toLocaleString(),
      subtext: "Regional fulfillment hubs online",
      icon: Building2,
      accent: "bg-amber-50 text-amber-700 ring-amber-200/70",
      description:
        "Number of operational regional fulfillment hubs online and receiving/dispatching inventory (Bengaluru, NCR, Mumbai, and Chennai).",
      calculation: "Count of fulfillment facilities where IsActive = true",
      highlights: [
        { label: "Online Hubs", value: summary.activeWarehouses.toLocaleString() },
        { label: "Telemetry Status", value: "All hubs reporting" },
      ],
    },
  ];

  const activeCard = cards.find((c) => c.key === selectedKey) ?? null;

  return (
    <>
      <section aria-label="KPI Summary" className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {cards.map((card) => {
          const Icon = card.icon;
          return (
            <div
              key={card.key}
              onClick={() => setSelectedKey(card.key)}
              role="button"
              tabIndex={0}
              onKeyDown={(e) => {
                if (e.key === "Enter" || e.key === " ") {
                  e.preventDefault();
                  setSelectedKey(card.key);
                }
              }}
              className="group cursor-pointer rounded-xl border border-stone-200/90 bg-white p-5 shadow-sm transition-all hover:border-orange-300 hover:shadow-md focus:outline-none focus:ring-2 focus:ring-orange-500/30"
            >
              <div className="flex items-start justify-between gap-3">
                <div>
                  <p className="flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-stone-500">
                    {card.label}
                    <Info className="h-3 w-3 text-stone-400 opacity-0 transition-opacity group-hover:opacity-100" />
                  </p>
                  <p className="mt-2 text-3xl font-bold tracking-tight text-stone-900 tabular-nums">
                    {loading ? "—" : card.value}
                  </p>
                </div>
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    setSelectedKey(card.key);
                  }}
                  aria-label={`View description for ${card.label}`}
                  title={`Click for ${card.label} details`}
                  className={`rounded-lg p-2.5 ring-1 transition-transform group-hover:scale-105 ${card.accent}`}
                >
                  <Icon className="h-5 w-5" />
                </button>
              </div>
              <p className="mt-3 text-xs text-stone-500">{card.subtext}</p>
            </div>
          );
        })}
      </section>

      {activeCard && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-stone-900/40 p-4 backdrop-blur-sm"
          role="dialog"
          aria-modal="true"
          aria-labelledby="kpi-detail-title"
          onClick={() => setSelectedKey(null)}
        >
          <div
            className="w-full max-w-md rounded-2xl border border-stone-200 bg-white shadow-2xl"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-start justify-between border-b border-stone-100 px-6 py-4">
              <div className="flex items-center gap-3">
                <div className={`rounded-lg p-2.5 ring-1 ${activeCard.accent}`}>
                  <activeCard.icon className="h-5 w-5" />
                </div>
                <div>
                  <h3 id="kpi-detail-title" className="text-base font-semibold text-stone-900">
                    {activeCard.label}
                  </h3>
                  <p className="text-xs text-stone-500">
                    Current Value:{" "}
                    <strong className="font-semibold text-stone-800 tabular-nums">
                      {activeCard.value}
                    </strong>
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={() => setSelectedKey(null)}
                className="rounded-lg p-1.5 text-stone-400 hover:bg-stone-100 hover:text-stone-600"
                aria-label="Close description"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <div className="space-y-4 px-6 py-5">
              <div>
                <p className="text-xs font-semibold uppercase tracking-wider text-stone-500">
                  Description
                </p>
                <p className="mt-1.5 text-sm leading-relaxed text-stone-700">
                  {activeCard.description}
                </p>
              </div>

              <div className="rounded-xl border border-stone-200 bg-[#FBF8F3] p-3.5">
                <p className="text-[11px] font-semibold uppercase tracking-wider text-stone-500">
                  Formula / Rule
                </p>
                <p className="mt-1 font-mono text-xs text-stone-800">
                  {activeCard.calculation}
                </p>
              </div>

              <div className="grid grid-cols-2 gap-3">
                {activeCard.highlights.map((item) => (
                  <div
                    key={item.label}
                    className="rounded-xl border border-stone-200/80 bg-white px-3.5 py-2.5"
                  >
                    <p className="text-[11px] text-stone-500">{item.label}</p>
                    <p className="mt-0.5 text-sm font-bold text-stone-900 tabular-nums">
                      {item.value}
                    </p>
                  </div>
                ))}
              </div>
            </div>

            <div className="flex items-center justify-end gap-2 border-t border-stone-100 px-6 py-4">
              {activeCard.key === "lowStock" && onFilterLowStock && (
                <button
                  type="button"
                  onClick={() => {
                    onFilterLowStock();
                    setSelectedKey(null);
                  }}
                  className="rounded-lg bg-orange-600 px-3.5 py-2 text-xs font-semibold text-white hover:bg-orange-700"
                >
                  Filter Low-Stock SKUs
                </button>
              )}
              <button
                type="button"
                onClick={() => setSelectedKey(null)}
                className="rounded-lg border border-stone-300 bg-white px-3.5 py-2 text-xs font-semibold text-stone-700 hover:bg-stone-50"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
