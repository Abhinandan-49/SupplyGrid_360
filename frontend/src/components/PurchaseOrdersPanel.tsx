"use client";

import { useState } from "react";
import {
  CheckCircle2,
  ClipboardList,
  PackageCheck,
  Plus,
  Send,
  Truck,
  XCircle,
} from "lucide-react";
import type {
  CreatePurchaseOrderPayload,
  InventoryItem,
  PurchaseOrder,
  PurchaseOrderStatus,
} from "@/types/inventory";

interface PurchaseOrdersPanelProps {
  orders: PurchaseOrder[];
  items: InventoryItem[];
  onCreateOrder: (payload: CreatePurchaseOrderPayload) => Promise<void>;
  onTransitionStatus: (id: string, status: PurchaseOrderStatus) => Promise<void>;
}

const SUPPLIERS = [
  "Apex Semiconductor Corp",
  "VoltGrid Power Systems",
  "Global Precision Hardware",
  "Nexus Fiber & Optics",
];

const PO_STATUS_STYLES: Record<PurchaseOrderStatus, string> = {
  Draft: "bg-stone-100 text-stone-700 ring-stone-200",
  Submitted: "bg-amber-50 text-amber-800 ring-amber-200",
  Dispatched: "bg-orange-50 text-orange-700 ring-orange-200",
  Received: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Cancelled: "bg-rose-50 text-rose-700 ring-rose-200",
};

export function PurchaseOrdersPanel({
  orders,
  items,
  onCreateOrder,
  onTransitionStatus,
}: PurchaseOrdersPanelProps) {
  const [statusFilter, setStatusFilter] = useState<"All" | PurchaseOrderStatus>("All");
  const [showForm, setShowForm] = useState(false);
  const [selectedItemId, setSelectedItemId] = useState(items[0]?.id ?? "");
  const [supplierName, setSupplierName] = useState(SUPPLIERS[0]);
  const [quantityOrdered, setQuantityOrdered] = useState("50");
  const [submitting, setSubmitting] = useState(false);
  const [busyOrderId, setBusyOrderId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const filteredOrders =
    statusFilter === "All"
      ? orders
      : orders.filter((po) => po.status === statusFilter);

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    setError(null);

    const targetItemId = selectedItemId || items[0]?.id;
    if (!targetItemId) {
      setError("Select an inventory SKU first.");
      return;
    }

    setSubmitting(true);
    try {
      await onCreateOrder({
        itemId: targetItemId,
        supplierName,
        quantityOrdered: Math.max(1, Math.floor(Number(quantityOrdered) || 1)),
      });
      setShowForm(false);
      setQuantityOrdered("50");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to create purchase order.");
    } finally {
      setSubmitting(false);
    }
  }

  async function handleTransition(id: string, next: PurchaseOrderStatus) {
    setBusyOrderId(id);
    setError(null);
    try {
      await onTransitionStatus(id, next);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Status transition failed.");
    } finally {
      setBusyOrderId(null);
    }
  }

  return (
    <div className="space-y-6">
      <section className="rounded-xl border border-stone-200/90 bg-white shadow-sm">
        <div className="flex flex-col gap-4 border-b border-stone-100 p-5 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-orange-50 text-orange-600 ring-1 ring-orange-200/70">
              <ClipboardList className="h-4 w-4" />
            </div>
            <div>
              <h2 className="text-base font-semibold text-stone-900">
                Supplier Purchase Order Pipeline
              </h2>
              <p className="text-xs text-stone-500">
                Enforces <span className="font-mono">Draft → Submitted → Dispatched → Received</span>; receiving atomically updates stock &amp; logs movements.
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={() => setShowForm((v) => !v)}
            className="inline-flex items-center gap-1.5 rounded-lg bg-orange-600 px-3.5 py-2 text-xs font-semibold text-white shadow-sm hover:bg-orange-700"
          >
            <Plus className="h-4 w-4" />
            {showForm ? "Close Form" : "New Purchase Order"}
          </button>
        </div>

        {showForm && (
          <form
            onSubmit={handleCreate}
            className="grid grid-cols-1 gap-4 border-b border-stone-200 bg-[#FBF8F3] p-5 sm:grid-cols-4"
          >
            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold text-stone-700">Target SKU</label>
              <select
                value={selectedItemId || items[0]?.id || ""}
                onChange={(e) => setSelectedItemId(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none"
              >
                {items.map((item) => (
                  <option key={item.id} value={item.id}>
                    {item.sku} — {item.name} ({item.quantity} on hand)
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-xs font-semibold text-stone-700">Supplier</label>
              <select
                value={supplierName}
                onChange={(e) => setSupplierName(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none"
              >
                {SUPPLIERS.map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
            </div>

            <div className="flex items-end gap-2">
              <div className="flex-1">
                <label className="block text-xs font-semibold text-stone-700">Qty</label>
                <input
                  type="number"
                  min={1}
                  required
                  value={quantityOrdered}
                  onChange={(e) => setQuantityOrdered(e.target.value)}
                  className="mt-1.5 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm tabular-nums text-stone-900 focus:border-orange-500 focus:outline-none"
                />
              </div>
              <button
                type="submit"
                disabled={submitting}
                className="rounded-lg bg-stone-900 px-4 py-2 text-sm font-semibold text-white hover:bg-stone-800 disabled:opacity-50"
              >
                {submitting ? "Creating..." : "Create"}
              </button>
            </div>
          </form>
        )}

        {error && (
          <div className="mx-5 mt-4 rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs font-medium text-rose-700">
            {error}
          </div>
        )}

        <div className="flex flex-wrap items-center gap-1.5 border-b border-stone-100 px-5 py-3">
          {(["All", "Draft", "Submitted", "Dispatched", "Received", "Cancelled"] as const).map(
            (st) => (
              <button
                key={st}
                type="button"
                onClick={() => setStatusFilter(st)}
                className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
                  statusFilter === st
                    ? "bg-orange-600 text-white"
                    : "bg-stone-100 text-stone-600 hover:bg-amber-50 hover:text-stone-900"
                }`}
              >
                {st}
              </button>
            )
          )}
        </div>

        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-stone-200 text-left text-sm">
            <thead className="bg-[#FBF8F3] text-xs font-semibold uppercase tracking-wider text-stone-500">
              <tr>
                <th className="px-5 py-3.5">PO Number</th>
                <th className="px-4 py-3.5">SKU &amp; Warehouse</th>
                <th className="px-4 py-3.5">Supplier</th>
                <th className="px-4 py-3.5 text-right">Qty / Total</th>
                <th className="px-4 py-3.5">Status</th>
                <th className="px-5 py-3.5 text-right">Workflow Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-stone-100 bg-white">
              {filteredOrders.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-5 py-10 text-center text-sm text-stone-500">
                    No purchase orders match this filter.
                  </td>
                </tr>
              ) : (
                filteredOrders.map((po) => {
                  const busy = busyOrderId === po.id;
                  return (
                    <tr key={po.id} className="hover:bg-amber-50/40">
                      <td className="px-5 py-4">
                        <span className="font-mono text-xs font-semibold text-orange-700">
                          {po.orderNumber}
                        </span>
                        <p className="mt-0.5 text-[11px] text-stone-400">
                          {new Date(po.createdAtUtc).toLocaleDateString()}
                        </p>
                      </td>

                      <td className="px-4 py-4">
                        <span className="rounded bg-stone-100 px-1.5 py-0.5 font-mono text-xs font-semibold text-stone-800">
                          {po.sku}
                        </span>
                        <p className="mt-1 text-xs font-medium text-stone-900">{po.itemName}</p>
                        <p className="text-[11px] text-stone-500">{po.warehouseName}</p>
                      </td>

                      <td className="px-4 py-4 text-xs font-medium text-stone-700">
                        {po.supplierName}
                      </td>

                      <td className="px-4 py-4 text-right tabular-nums">
                        <p className="font-semibold text-stone-900">
                          +{po.quantityOrdered} units
                        </p>
                        <p className="text-xs text-stone-500">
                          ${po.totalCost.toLocaleString(undefined, { minimumFractionDigits: 2 })}
                        </p>
                      </td>

                      <td className="px-4 py-4">
                        <span
                          className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ${
                            PO_STATUS_STYLES[po.status]
                          }`}
                        >
                          {po.status}
                        </span>
                      </td>

                      <td className="px-5 py-4 text-right">
                        <div className="inline-flex items-center gap-1.5">
                          {po.status === "Draft" && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void handleTransition(po.id, "Submitted")}
                              className="inline-flex items-center gap-1 rounded-lg border border-amber-200 bg-amber-50 px-2.5 py-1.5 text-xs font-semibold text-amber-800 hover:bg-amber-100 disabled:opacity-50"
                            >
                              <Send className="h-3.5 w-3.5" />
                              Submit
                            </button>
                          )}

                          {po.status === "Submitted" && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void handleTransition(po.id, "Dispatched")}
                              className="inline-flex items-center gap-1 rounded-lg border border-orange-200 bg-orange-50 px-2.5 py-1.5 text-xs font-semibold text-orange-700 hover:bg-orange-100 disabled:opacity-50"
                            >
                              <Truck className="h-3.5 w-3.5" />
                              Dispatch
                            </button>
                          )}

                          {po.status === "Dispatched" && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void handleTransition(po.id, "Received")}
                              className="inline-flex items-center gap-1 rounded-lg border border-emerald-200 bg-emerald-600 px-2.5 py-1.5 text-xs font-semibold text-white hover:bg-emerald-700 disabled:opacity-50"
                            >
                              <PackageCheck className="h-3.5 w-3.5" />
                              Receive Into Stock
                            </button>
                          )}

                          {(po.status === "Draft" ||
                            po.status === "Submitted" ||
                            po.status === "Dispatched") && (
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void handleTransition(po.id, "Cancelled")}
                              className="inline-flex items-center gap-1 rounded-lg border border-stone-200 bg-white px-2.5 py-1.5 text-xs font-medium text-stone-600 hover:bg-stone-100 disabled:opacity-50"
                            >
                              <XCircle className="h-3.5 w-3.5" />
                              Cancel
                            </button>
                          )}

                          {po.status === "Received" && (
                            <span className="inline-flex items-center gap-1 text-xs font-medium text-emerald-600">
                              <CheckCircle2 className="h-3.5 w-3.5" />
                              Stock Credited
                            </span>
                          )}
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
    </div>
  );
}
