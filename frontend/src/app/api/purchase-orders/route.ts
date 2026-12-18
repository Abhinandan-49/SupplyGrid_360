import { NextRequest, NextResponse } from "next/server";
import { createPurchaseOrder, getPurchaseOrders } from "@/lib/store";
import type { CreatePurchaseOrderPayload } from "@/types/inventory";

export async function GET(request: NextRequest) {
  const { searchParams } = new URL(request.url);
  const orders = getPurchaseOrders(searchParams.get("status"));

  return NextResponse.json(orders, {
    status: 200,
    headers: { "X-Data-Source": "supplygrid-cloud-api" },
  });
}

export async function POST(request: NextRequest) {
  try {
    const body = (await request.json()) as CreatePurchaseOrderPayload;
    const outcome = createPurchaseOrder(body);

    if (!outcome.order) {
      return NextResponse.json(
        { error: outcome.error, detail: outcome.error },
        { status: outcome.status }
      );
    }

    return NextResponse.json(outcome.order, {
      status: 201,
      headers: { "X-Data-Source": "supplygrid-cloud-api" },
    });
  } catch {
    return NextResponse.json(
      { error: "Invalid JSON payload.", detail: "Invalid JSON payload." },
      { status: 400 }
    );
  }
}
