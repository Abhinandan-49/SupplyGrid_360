import type {
  AdjustStockPayload,
  AdjustStockResponse,
  CreateInventoryPayload,
  CreatePurchaseOrderPayload,
  InventoryItem,
  InventoryResponse,
  PurchaseOrder,
  PurchaseOrderStatus,
  StockMovement,
  WarehouseSummary,
} from "@/types/inventory";

const configuredBase = process.env.NEXT_PUBLIC_API_URL?.trim().replace(/\/+$/, "") || "";

export const isExternalBackendConfigured = Boolean(configuredBase);

function apiUrl(path: string): string {
  return configuredBase ? `${configuredBase}${path}` : path;
}

async function parseErrorMessage(res: Response): Promise<string> {
  try {
    const body = await res.json();
    return body?.detail || body?.error || body?.title || `Request failed (${res.status})`;
  } catch {
    return `Request failed with status ${res.status}`;
  }
}

export interface ApiFetchResult<T> {
  data: T;
  cacheHeader: string | null;
  latencyMs: number;
}

export async function fetchInventory(params: {
  search?: string;
  category?: string;
  warehouseId?: string;
  status?: string;
  lowStockOnly?: boolean;
}): Promise<ApiFetchResult<InventoryResponse>> {
  const qs = new URLSearchParams();
  if (params.search?.trim()) qs.set("search", params.search.trim());
  if (params.category && params.category !== "All") qs.set("category", params.category);
  if (params.warehouseId && params.warehouseId !== "All") qs.set("warehouseId", params.warehouseId);
  if (params.status && params.status !== "All") qs.set("status", params.status);
  if (params.lowStockOnly) qs.set("lowStockOnly", "true");

  const query = qs.toString();
  const startedAt = performance.now();
  const res = await fetch(apiUrl(`/api/inventory${query ? `?${query}` : ""}`), {
    cache: "no-store",
  });
  const latencyMs = Math.max(1, Math.round(performance.now() - startedAt));

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return {
    data: await res.json(),
    cacheHeader: res.headers.get("X-Cache"),
    latencyMs,
  };
}

export async function fetchWarehouses(): Promise<ApiFetchResult<WarehouseSummary[]>> {
  const startedAt = performance.now();
  const res = await fetch(apiUrl("/api/warehouses"), { cache: "no-store" });
  const latencyMs = Math.max(1, Math.round(performance.now() - startedAt));

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return {
    data: await res.json(),
    cacheHeader: res.headers.get("X-Cache"),
    latencyMs,
  };
}

export async function fetchMovements(params?: {
  warehouseId?: string;
  limit?: number;
}): Promise<StockMovement[]> {
  const qs = new URLSearchParams();
  if (params?.warehouseId && params.warehouseId !== "All") qs.set("warehouseId", params.warehouseId);
  if (params?.limit) qs.set("limit", String(params.limit));

  const query = qs.toString();
  const res = await fetch(apiUrl(`/api/movements${query ? `?${query}` : ""}`), {
    cache: "no-store",
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }
  return res.json();
}

export async function createSku(payload: CreateInventoryPayload): Promise<InventoryItem> {
  const res = await fetch(apiUrl("/api/inventory"), {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return res.json();
}

export async function adjustSkuStock(
  id: string,
  payload: AdjustStockPayload
): Promise<AdjustStockResponse> {
  const res = await fetch(apiUrl(`/api/inventory/${id}/stock`), {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return res.json();
}

export async function fetchPurchaseOrders(status?: string): Promise<PurchaseOrder[]> {
  const qs = new URLSearchParams();
  if (status && status !== "All") qs.set("status", status);

  const query = qs.toString();
  const res = await fetch(apiUrl(`/api/purchase-orders${query ? `?${query}` : ""}`), {
    cache: "no-store",
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return res.json();
}

export async function createPurchaseOrder(
  payload: CreatePurchaseOrderPayload
): Promise<PurchaseOrder> {
  const res = await fetch(apiUrl("/api/purchase-orders"), {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(payload),
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return res.json();
}

export async function updatePurchaseOrderStatus(
  id: string,
  status: PurchaseOrderStatus
): Promise<PurchaseOrder> {
  const res = await fetch(apiUrl(`/api/purchase-orders/${id}/status`), {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ status }),
  });

  if (!res.ok) {
    throw new Error(await parseErrorMessage(res));
  }

  return res.json();
}
