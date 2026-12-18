import { NextRequest, NextResponse } from "next/server";
import { adjustInventoryStock } from "@/lib/store";
import type { AdjustStockPayload } from "@/types/inventory";

export async function PATCH(
  request: NextRequest,
  context: { params: Promise<{ id: string }> }
) {
  try {
    const { id } = await context.params;
    const body = (await request.json()) as AdjustStockPayload;
    const outcome = adjustInventoryStock(id, body);

    if (!outcome.result) {
      return NextResponse.json(
        { error: outcome.error, detail: outcome.error },
        { status: outcome.status }
      );
    }

    return NextResponse.json(outcome.result, {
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
