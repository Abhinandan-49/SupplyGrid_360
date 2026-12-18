"use client";

import { useCallback, useEffect, useState } from "react";
import {
  BarChart3,
  Boxes,
  CheckCircle2,
  ClipboardList,
  Layers,
  Plus,
  RefreshCw,
  Server,
} from "lucide-react";
import { ActivityFeed } from "@/components/ActivityFeed";
import { AddSkuModal } from "@/components/AddSkuModal";
import { AdjustStockModal } from "@/components/AdjustStockModal";
import { AnalyticsPanel } from "@/components/AnalyticsPanel";
import { InventoryTable } from "@/components/InventoryTable";
import { KpiCards } from "@/components/KpiCards";
import { PurchaseOrdersPanel } from "@/components/PurchaseOrdersPanel";
import { WarehouseOverview } from "@/components/WarehouseOverview";
import {
  adjustSkuStock,
  createPurchaseOrder,
  createSku,
  fetchInventory,
  fetchMovements,
  fetchPurchaseOrders,
  fetchWarehouses,
  isExternalBackendConfigured,
  updatePurchaseOrderStatus,
} from "@/lib/api";
import type {
  AdjustStockPayload,
  CreateInventoryPayload,
  CreatePurchaseOrderPayload,
  DashboardKpi,
  InventoryItem,
  MovementType,
  PurchaseOrder,
  PurchaseOrderStatus,
  StockMovement,
  WarehouseSummary,
} from "@/types/inventory";

type ActiveTab = "inventory" | "purchase-orders" | "analytics";

const EMPTY_KPI: DashboardKpi = {
  totalSkus: 0,
  totalStockUnits: 0,
  lowStockAlerts: 0,
  criticalAlerts: 0,
  activeWarehouses: 0,
  totalInventoryValue: 0,
};

export default function SupplyGridDashboardPage() {
  const [activeTab, setActiveTab] = useState<ActiveTab>("inventory");
  const [items, setItems] = useState<InventoryItem[]>([]);
  const [allItems, setAllItems] = useState<InventoryItem[]>([]);
  const [summary, setSummary] = useState<DashboardKpi>(EMPTY_KPI);
  const [warehouses, setWarehouses] = useState<WarehouseSummary[]>([]);
  const [movements, setMovements] = useState<StockMovement[]>([]);
  const [purchaseOrders, setPurchaseOrders] = useState<PurchaseOrder[]>([]);

  const [search, setSearch] = useState("");
  const [selectedWarehouseId, setSelectedWarehouseId] = useState("All");
  const [selectedStatus, setSelectedStatus] = useState("All");

  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [cacheHeader, setCacheHeader] = useState<string | null>(null);
  const [latencyMs, setLatencyMs] = useState<number | null>(null);
  const [errorBanner, setErrorBanner] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);

  const [addModalOpen, setAddModalOpen] = useState(false);
  const [adjustItem, setAdjustItem] = useState<InventoryItem | null>(null);
  const [adjustMode, setAdjustMode] = useState<MovementType>("RESTOCK");

  const showToast = useCallback((message: string) => {
    setToast(message);
    setTimeout(() => {
      setToast((prev) => (prev === message ? null : prev));
    }, 3800);
  }, []);

  const loadDashboard = useCallback(async () => {
    setRefreshing(true);
    setErrorBanner(null);
    try {
      const [invRes, fullInvRes, whRes, mvList, poList] = await Promise.all([
        fetchInventory({
          search,
          warehouseId: selectedWarehouseId,
          status: selectedStatus,
        }),
        fetchInventory({}),
        fetchWarehouses(),
        fetchMovements({
          warehouseId: selectedWarehouseId,
          limit: 25,
        }),
        fetchPurchaseOrders(),
      ]);

      setItems(invRes.data.items);
      setAllItems(fullInvRes.data.items);
      setSummary(invRes.data.summary);
      setCacheHeader(invRes.cacheHeader);
      setLatencyMs(invRes.latencyMs);
      setWarehouses(whRes.data);
      setMovements(mvList);
      setPurchaseOrders(poList);
    } catch (err) {
      setErrorBanner(
        err instanceof Error ? err.message : "Unable to load SupplyGrid 360 telemetry."
      );
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [search, selectedWarehouseId, selectedStatus]);

  useEffect(() => {
    const timer = setTimeout(() => {
      void loadDashboard();
    }, 150);
    return () => clearTimeout(timer);
  }, [loadDashboard]);

  async function handleCreateSku(payload: CreateInventoryPayload) {
    const created = await createSku(payload);
    showToast(`Added SKU ${created.sku} (${created.quantity} units)`);
    await loadDashboard();
  }

  async function handleAdjustStock(id: string, payload: AdjustStockPayload) {
    const res = await adjustSkuStock(id, payload);
    const verb = payload.type === "RESTOCK" ? "Restocked" : "Dispatched";
    showToast(`${verb} ${payload.quantity} units for ${res.item.sku}`);
    await loadDashboard();
  }

  async function handleCreatePurchaseOrder(payload: CreatePurchaseOrderPayload) {
    const created = await createPurchaseOrder(payload);
    showToast(`Created Purchase Order ${created.orderNumber} for ${created.sku}`);
    await loadDashboard();
  }

  async function handleTransitionOrderStatus(id: string, status: PurchaseOrderStatus) {
    const updated = await updatePurchaseOrderStatus(id, status);
    if (status === "Received") {
      showToast(
        `Received ${updated.orderNumber}: +${updated.quantityOrdered} units added to ${updated.sku}`
      );
    } else {
      showToast(`Purchase Order ${updated.orderNumber} moved to ${updated.status}`);
    }
    await loadDashboard();
  }

  async function handleRaiseReorderPo(payload: CreatePurchaseOrderPayload) {
    const created = await createPurchaseOrder(payload);
    showToast(`Draft PO ${created.orderNumber} raised for ${created.sku}`);
    setActiveTab("purchase-orders");
    await loadDashboard();
  }

  const openPoCount = purchaseOrders.filter(
    (p) => p.status !== "Received" && p.status !== "Cancelled"
  ).length;

  return (
    <div className="min-h-screen bg-[#FAF7F2]">
      <header className="border-b-2 border-orange-500/80 bg-gradient-to-r from-[#2A1F1A] via-[#34261F] to-[#2A1F1A] text-[#FFFDF9] shadow-md">
        <div className="mx-auto flex max-w-7xl flex-col gap-4 px-4 py-4 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8">
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-orange-500 shadow-lg shadow-orange-950/40">
              <Boxes className="h-5 w-5 text-white" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-lg font-bold tracking-tight text-white">
                  SupplyGrid 360
                </h1>
                <span className="rounded-full bg-orange-500/20 px-2.5 py-0.5 text-[11px] font-semibold text-orange-200 ring-1 ring-orange-400/40">
                  Control Tower
                </span>
              </div>
              <p className="text-xs text-stone-300">
                Real-Time Warehouse Stock Tracking, PO Pipeline &amp; Supply Chain Telemetry
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2.5">
            <div className="inline-flex items-center gap-2 rounded-lg border border-stone-700/80 bg-stone-950/50 px-3 py-1.5 text-xs text-stone-100">
              <span className="h-2 w-2 animate-pulse rounded-full bg-emerald-400" />
              <Server className="h-3.5 w-3.5 text-stone-400" />
              <span className="font-medium">
                {isExternalBackendConfigured
                  ? ".NET 8 + Redis API"
                  : "SupplyGrid Cloud API"}
              </span>
              {cacheHeader && (
                <span
                  className={`rounded px-1.5 py-0.5 font-mono text-[10px] font-semibold ${
                    cacheHeader === "HIT"
                      ? "bg-emerald-500/20 text-emerald-300"
                      : "bg-amber-500/20 text-amber-200"
                  }`}
                >
                  X-Cache: {cacheHeader}
                </span>
              )}
              {latencyMs !== null && (
                <span className="font-mono text-[10px] text-stone-400 tabular-nums">
                  {latencyMs}ms
                </span>
              )}
            </div>

            <button
              type="button"
              onClick={() => void loadDashboard()}
              disabled={refreshing}
              className="inline-flex items-center gap-1.5 rounded-lg border border-stone-600 bg-stone-800/80 px-3 py-2 text-xs font-semibold text-stone-100 shadow-sm hover:bg-stone-700 disabled:opacity-60"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${refreshing ? "animate-spin" : ""}`} />
              Refresh
            </button>

            <button
              type="button"
              onClick={() => setAddModalOpen(true)}
              className="inline-flex items-center gap-1.5 rounded-lg bg-orange-500 px-3.5 py-2 text-xs font-semibold text-white shadow-sm hover:bg-orange-400"
            >
              <Plus className="h-4 w-4" />
              Add SKU
            </button>
          </div>
        </div>

        {/* Navigation Tabs */}
        <div className="mx-auto flex max-w-7xl gap-1 px-4 sm:px-6 lg:px-8">
          <button
            type="button"
            onClick={() => setActiveTab("inventory")}
            className={`inline-flex items-center gap-2 border-b-2 px-4 py-2.5 text-xs font-semibold transition-colors ${
              activeTab === "inventory"
                ? "border-orange-400 text-white"
                : "border-transparent text-stone-300 hover:text-white"
            }`}
          >
            <Layers className="h-3.5 w-3.5" />
            Inventory &amp; Operations
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("purchase-orders")}
            className={`inline-flex items-center gap-2 border-b-2 px-4 py-2.5 text-xs font-semibold transition-colors ${
              activeTab === "purchase-orders"
                ? "border-orange-400 text-white"
                : "border-transparent text-stone-300 hover:text-white"
            }`}
          >
            <ClipboardList className="h-3.5 w-3.5" />
            Purchase Orders
            {openPoCount > 0 && (
              <span className="rounded-full bg-orange-500/30 px-1.5 py-0.5 text-[10px] font-bold text-orange-200 tabular-nums">
                {openPoCount}
              </span>
            )}
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("analytics")}
            className={`inline-flex items-center gap-2 border-b-2 px-4 py-2.5 text-xs font-semibold transition-colors ${
              activeTab === "analytics"
                ? "border-orange-400 text-white"
                : "border-transparent text-stone-300 hover:text-white"
            }`}
          >
            <BarChart3 className="h-3.5 w-3.5" />
            Reorder &amp; Analytics
            {summary.lowStockAlerts > 0 && (
              <span className="rounded-full bg-amber-500/30 px-1.5 py-0.5 text-[10px] font-bold text-amber-200 tabular-nums">
                {summary.lowStockAlerts}
              </span>
            )}
          </button>
        </div>
      </header>

      <main className="mx-auto max-w-7xl space-y-6 px-4 py-6 sm:px-6 lg:px-8">
        {toast && (
          <div className="flex items-center gap-2 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-medium text-emerald-800 shadow-sm">
            <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-600" />
            <span>{toast}</span>
          </div>
        )}

        {errorBanner && (
          <div className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm font-medium text-rose-800">
            {errorBanner}
          </div>
        )}

        <KpiCards
          summary={summary}
          loading={loading}
          onFilterLowStock={() => {
            setActiveTab("inventory");
            setSelectedStatus("Low Stock");
          }}
        />

        {activeTab === "inventory" && (
          <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
            <div className="lg:col-span-8">
              <InventoryTable
                items={items}
                warehouses={warehouses}
                search={search}
                selectedWarehouseId={selectedWarehouseId}
                selectedStatus={selectedStatus}
                loading={loading}
                onSearchChange={setSearch}
                onWarehouseChange={setSelectedWarehouseId}
                onStatusChange={setSelectedStatus}
                onOpenAdjust={(item, mode) => {
                  setAdjustItem(item);
                  setAdjustMode(mode);
                }}
              />
            </div>

            <aside className="space-y-6 lg:col-span-4">
              <WarehouseOverview
                warehouses={warehouses}
                selectedWarehouseId={selectedWarehouseId}
                onSelectWarehouse={setSelectedWarehouseId}
              />
              <ActivityFeed movements={movements} />
            </aside>
          </div>
        )}

        {activeTab === "purchase-orders" && (
          <PurchaseOrdersPanel
            orders={purchaseOrders}
            items={allItems}
            onCreateOrder={handleCreatePurchaseOrder}
            onTransitionStatus={handleTransitionOrderStatus}
          />
        )}

        {activeTab === "analytics" && (
          <AnalyticsPanel
            items={allItems}
            onRaiseReorderPo={handleRaiseReorderPo}
          />
        )}
      </main>

      <AddSkuModal
        open={addModalOpen}
        warehouses={warehouses}
        onClose={() => setAddModalOpen(false)}
        onSubmit={handleCreateSku}
      />

      <AdjustStockModal
        item={adjustItem}
        initialMode={adjustMode}
        onClose={() => setAdjustItem(null)}
        onSubmit={handleAdjustStock}
      />
    </div>
  );
}
