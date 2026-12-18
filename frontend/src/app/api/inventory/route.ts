import { NextRequest, NextResponse } from "next/server";
import { createInventoryItem, queryInventory } from "@/lib/store";
import type { CreateInventoryPayload } from "@/types/inventory";

export async function GET(request: NextRequest) {
  const { searchParams } = new URL(request.url);

  const { data, cacheHit } = queryInventory({
    search: searchParams.get("search"),
    category: searchParams.get("category"),
    warehouseId: searchParams.get("warehouseId"),
    status: searchParams.get("status"),
    lowStockOnly: searchParams.get("lowStockOnly") === "true",
  });

  return NextResponse.json(data, {
    status: 200,
    headers: {
      "X-Cache": cacheHit ? "HIT" : "MISS",
      "X-Data-Source": "supplygrid-cloud-api",
    },
  });
}

export async function POST(request: NextRequest) {
  try {
    const body = (await request.json()) as CreateInventoryPayload;
    const result = createInventoryItem(body);

    if (!result.item) {
      return NextResponse.json(
        { error: result.error, detail: result.error },
        { status: result.status }
      );
    }

    return NextResponse.json(result.item, {
      status: 201,
      headers: { "X-Data-Source": "nextjs-fallback" },
    });
  } catch {
    return NextResponse.json(
      { error: "Invalid JSON payload.", detail: "Invalid JSON payload." },
      { status: 400 }
    );
  }
}
