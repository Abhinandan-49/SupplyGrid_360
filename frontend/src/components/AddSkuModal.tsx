"use client";

import { useState } from "react";
import { Plus, X } from "lucide-react";
import type { CreateInventoryPayload, WarehouseSummary } from "@/types/inventory";

interface AddSkuModalProps {
  open: boolean;
  warehouses: WarehouseSummary[];
  onClose: () => void;
  onSubmit: (payload: CreateInventoryPayload) => Promise<void>;
}

const CATEGORIES = [
  "Electronics",
  "Hardware",
  "Networking",
  "Power Systems",
  "Automation",
  "Peripherals",
  "Packaging",
];

export function AddSkuModal({ open, warehouses, onClose, onSubmit }: AddSkuModalProps) {
  const [sku, setSku] = useState("");
  const [name, setName] = useState("");
  const [category, setCategory] = useState("Electronics");
  const [warehouseId, setWarehouseId] = useState(warehouses[0]?.id ?? "wh-blr-01");
  const [quantity, setQuantity] = useState("50");
  const [reorderThreshold, setReorderThreshold] = useState("20");
  const [unitCost, setUnitCost] = useState("125.00");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!open) return null;

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);

    if (!sku.trim() || !name.trim()) {
      setError("SKU code and product name are required.");
      return;
    }

    setSubmitting(true);
    try {
      await onSubmit({
        sku: sku.trim().toUpperCase(),
        name: name.trim(),
        category,
        warehouseId: warehouseId || warehouses[0]?.id || "wh-blr-01",
        quantity: Number(quantity) || 0,
        reorderThreshold: Number(reorderThreshold) || 0,
        unitCost: Number(unitCost) || 0,
      });
      setSku("");
      setName("");
      setQuantity("50");
      setReorderThreshold("20");
      setUnitCost("125.00");
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to create SKU.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-stone-900/40 p-4 backdrop-blur-sm"
      role="dialog"
      aria-modal="true"
      aria-labelledby="add-sku-title"
    >
      <div className="w-full max-w-lg rounded-2xl border border-stone-200 bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-stone-100 px-6 py-4">
          <div>
            <h3 id="add-sku-title" className="text-base font-semibold text-stone-900">
              Add New Inventory SKU
            </h3>
            <p className="text-xs text-stone-500">
              Register a new product SKU and assign initial warehouse stock.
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
          {error && (
            <div className="rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-xs font-medium text-rose-700">
              {error}
            </div>
          )}

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div>
              <label className="block text-xs font-semibold text-stone-700">
                SKU Code
              </label>
              <input
                type="text"
                required
                placeholder="e.g. ELC-GPU-950"
                value={sku}
                onChange={(e) => setSku(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 font-mono text-sm uppercase text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-stone-700">
                Category
              </label>
              <select
                value={category}
                onChange={(e) => setCategory(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              >
                {CATEGORIES.map((cat) => (
                  <option key={cat} value={cat}>
                    {cat}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-stone-700">
              Item Name
            </label>
            <input
              type="text"
              required
              placeholder="e.g. Enterprise Rackmount Edge Server"
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-stone-700">
              Target Warehouse
            </label>
            <select
              value={warehouseId}
              onChange={(e) => setWarehouseId(e.target.value)}
              className="mt-1.5 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
            >
              {warehouses.map((wh) => (
                <option key={wh.id} value={wh.id}>
                  {wh.code} — {wh.name}
                </option>
              ))}
            </select>
          </div>

          <div className="grid grid-cols-3 gap-3">
            <div>
              <label className="block text-xs font-semibold text-stone-700">
                Initial Qty
              </label>
              <input
                type="number"
                min={0}
                required
                value={quantity}
                onChange={(e) => setQuantity(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm tabular-nums text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-stone-700">
                Reorder Threshold
              </label>
              <input
                type="number"
                min={0}
                required
                value={reorderThreshold}
                onChange={(e) => setReorderThreshold(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm tabular-nums text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-stone-700">
                Unit Cost ($)
              </label>
              <input
                type="number"
                min={0}
                step="0.01"
                required
                value={unitCost}
                onChange={(e) => setUnitCost(e.target.value)}
                className="mt-1.5 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm tabular-nums text-stone-900 focus:border-orange-500 focus:outline-none focus:ring-2 focus:ring-orange-500/20"
              />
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
              disabled={submitting}
              className="inline-flex items-center gap-1.5 rounded-lg bg-orange-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-orange-700 disabled:opacity-50"
            >
              <Plus className="h-4 w-4" />
              {submitting ? "Adding SKU..." : "Create SKU"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
