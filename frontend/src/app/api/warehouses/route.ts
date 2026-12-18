import { NextResponse } from "next/server";
import { getWarehouseSummaries } from "@/lib/store";

export async function GET() {
  const { data, cacheHit } = getWarehouseSummaries();
  return NextResponse.json(data, {
    status: 200,
    headers: {
      "X-Cache": cacheHit ? "HIT" : "MISS",
      "X-Data-Source": "supplygrid-cloud-api",
    },
  });
}
