import { NextRequest, NextResponse } from "next/server";
import { getMovements } from "@/lib/store";

export async function GET(request: NextRequest) {
  const { searchParams } = new URL(request.url);
  const limitParam = Number(searchParams.get("limit") ?? "25");

  const movements = getMovements({
    warehouseId: searchParams.get("warehouseId"),
    type: searchParams.get("type"),
    limit: Number.isFinite(limitParam) ? limitParam : 25,
  });

  return NextResponse.json(movements, {
    status: 200,
    headers: { "X-Data-Source": "supplygrid-cloud-api" },
  });
}
