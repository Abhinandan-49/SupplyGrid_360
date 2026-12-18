"use client";

import { useEffect, useState } from "react";
import { ArrowDownRight, ArrowUpRight, X } from "lucide-react";
import { calculateStatus } from "@/lib/store";
import type { AdjustStockPayload, InventoryItem, MovementType } from "@/types/inventory";

interface AdjustStockModalProps {
  item: InventoryItem | null;
  initialMode: MovementType;
  onClose: () => void;
  onSubmit: (id: string, payload: AdjustStockPayload) => Promise<void>;
}

export function AdjustStockModal({
  item,
  initialMode,
  onClose,
  onSubmit,
}: AdjustStockModalProps) {
  const [mode, setMode] = useState<MovementType>(initialMode);
  const [quantity, setQuantity] = useState("10");
  const [reason, setReason] = useState("");
  const [performedBy, setPerformedBy] = useState("Operations Lead");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setMode(initialMode);
    setQuantity(initialMode === "RESTOCK" ? "25" : "5");
    setReason("");
    setError(null);
  }, [item, initialMode]);

  if (!item) return null;

  const qtyNum = Math.max(0, Math.floor(Number(quantity) || 0));
  const projectedQuantity =
    mode === "RESTOCK" ? item.quantity + qtyNum : item.quantity - qtyNum;
  const projectedStatus = calculateStatus(
    Math.max(0, projectedQuantity),
    item.reorderThreshold
  );
  const isInvalidDispatch = mode === "DISPATCH" && qtyNum > item.quantity;

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!item) return;

    setError(null);
    if (qtyNum <= 0) {
      setError("Quantity must be greater than zero.");
      return;
    }

    if (isInvalidDispatch) {
      setError(`Cannot dispatch ${qtyNum} units when only ${item.quantity} are on hand.`);
      return;
    }

    setSubmitting(true);
    try {
      await onSubmit(item.id, {
        type: mode,
        quantity: qtyNum,
        reason:
          reason.trim() ||
          (mode === "RESTOCK" ? "Scheduled supplier replenishment" : "Customer order fulfillment"),
        performedBy: performedBy.trim() || "Operations Lead",
      });
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Stock adjustment failed.");
    } finally {
      setSubmitting(false);
    }
  }

  const presets = mode === "RESTOCK" ? [10, 25, 50, 100] : [1, 5, 10, 25];

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-stone-900/40 p-4 backdrop-blur-sm"
      role="dialog"
      aria-modal="true"
      aria-labelledby="adjust-stock-title"
    >
      <div className="w-full max-w-md rounded-2xl border border-stone-200 bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-stone-100 px-6 py-4">
          <div>
            <h3 id="adjust-stock-title" className="text-base font-semibold text-stone-900">
              Adjust Stock Level
            </h3>
            <p className="mt-0.5 font-mono text-xs text-stone-500">
              {item.sku} · {item.warehouseName}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-stone-400 hover:bg-stone-100 hover:text-stone-600"
            aria-label="Close modal"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4 px-6 py-5">
          <div className="rounded-xl border border-stone-200 bg-[#FBF8F3] p-3.5">
            <p className="text-sm font-semibold text-stone-900">{item.name}</p>
            <div className="mt-1.5 flex items-center justify-between text-xs text-stone-600">
              <span>
                Current: <strong className="tabular-nums text-stone-900">{item.quantity}</strong> units
              </span>
              <span>
                Threshold: <strong className="tabular-nums text-stone-900">{item.reorderThreshold}</strong>
              </span>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-2 rounded-lg bg-stone-100 p-1">
            <button
              type="button"
              onClick={() => setMode("RESTOCK")}
              className={`inline-flex items-center justify-center gap-1.5 rounded-md py-2 text-xs font-semibold transition-all ${
                mode === "RESTOCK"
                  ? "bg-emerald-600 text-white shadow-sm"
                  : "text-stone-600 hover:text-stone-900"
              }`}
            >
              <ArrowUpRight className="h-3.5 w-3.5" />
              + Restock
            </button>
            <button
              type="button"
              onClick={() => setMode("DISPATCH")}
              className={`inline-flex items-center justify-center gap-1.5 rounded-md py-2 text-xs font-semibold transition-all ${
                mode === "DISPATCH"
                  ? "bg-rose-600 text-white shadow-sm"
                  : "text-stone-600 hover:text-stone-900"
              }`}
            >
              <ArrowDownRight className="h-3.5 w-3.5" />
              - Dispatch
            </button>
          </div>

          {error && (
            <div className="rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs font-medium text-rose-700">
              {error}
            </div>
          )}

          <div>
            <div className="flex items-center justify-between">
              <label className="text-xs font-semibold text-stone-700">Quantity</label>
              <div className="flex gap-1.5">
                {presets.map((preset) => (
                  <button
                    key={preset}
                    type="button"
                    onClick={() => setQuantity(String(preset))}
                    className="rounded border border-stone-200 bg-stone-50 px-2 py-0.5 text-[11px] font-medium text-stone-700 hover:bg-amber-50"
                  >
                    {mode === "RESTOCK" ? `+${preset}` : `-${preset}`}
                  </button>
                ))}
              </div>
            </div>
            <input
              type="number"
              min={1}
              required
              value={quantity}
              onChange={(e) => setQuantity(e.target.value)}
              className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm tabular-nums text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
            />
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div>
              <label className="block text-xs font-semibold text-stone-700">Reason</label>
              <input
                type="text"
                placeholder={mode === "RESTOCK" ? "e.g. PO-9921 received" : "e.g. Line assembly order"}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-stone-700">Performed By</label>
              <input
                type="text"
                value={performedBy}
                onChange={(e) => setPerformedBy(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
            </div>
          </div>

          <div className="flex items-center justify-between rounded-lg border border-stone-200 bg-[#FBF8F3] px-3.5 py-2.5 text-xs">
            <span className="text-stone-600">Projected Stock:</span>
            <div className="flex items-center gap-2">
              <strong
                className={`tabular-nums ${
                  isInvalidDispatch ? "text-rose-600" : "text-stone-900"
                }`}
              >
                {projectedQuantity} units
              </strong>
              {!isInvalidDispatch && (
                <span
                  className={`rounded-full px-2 py-0.5 text-[11px] font-semibold ${
                    projectedStatus === "In Stock"
                      ? "bg-emerald-100 text-emerald-700"
                      : projectedStatus === "Low Stock"
                        ? "bg-amber-100 text-amber-800"
                        : "bg-rose-100 text-rose-700"
                  }`}
                >
                  {projectedStatus}
                </span>
              )}
            </div>
          </div>

          <div className="flex items-center justify-end gap-2.5 border-t border-stone-100 pt-4">
            <button
              type="button"
              onClick={onClose}
              className="rounded-lg border border-stone-300 bg-white px-4 py-2 text-sm font-medium text-stone-700 hover:bg-stone-50"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={submitting || isInvalidDispatch}
              className={`rounded-lg px-4 py-2 text-sm font-semibold text-white shadow-sm disabled:opacity-50 ${
                mode === "RESTOCK"
                  ? "bg-emerald-600 hover:bg-emerald-700"
                  : "bg-rose-600 hover:bg-rose-700"
              }`}
            >
              {submitting
                ? "Updating..."
                : mode === "RESTOCK"
                  ? "Confirm Restock"
                  : "Confirm Dispatch"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
