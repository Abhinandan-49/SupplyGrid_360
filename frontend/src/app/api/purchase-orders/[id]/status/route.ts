import { NextRequest, NextResponse } from "next/server";
import { updatePurchaseOrderStatus } from "@/lib/store";
import type { UpdatePurchaseOrderStatusPayload } from "@/types/inventory";

export async function PATCH(
  request: NextRequest,
  context: { params: Promise<{ id: string }> }
) {
  try {
    const { id } = await context.params;
    const body = (await request.json()) as UpdatePurchaseOrderStatusPayload;
    const outcome = updatePurchaseOrderStatus(id, body.status);

    if (!outcome.order) {
      return NextResponse.json(
        { error: outcome.error, detail: outcome.error },
        { status: outcome.status }
      );
    }

    return NextResponse.json(outcome.order, {
      status: 200,
      headers: { "X-Data-Source": "supplygrid-cloud-api" },
    });
  } catch {
    return NextResponse.json(
      { error: "Invalid JSON payload.", detail: "Invalid JSON payload." },
      { status: 400 }
    );
  }
}
