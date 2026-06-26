import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

// --- Models (mirror backend SaleInZim.Application/Features/Inventory) ---------

export type StockMovementType =
  | 'Opening'
  | 'Receipt'
  | 'Issue'
  | 'Adjustment'
  | 'Transfer';

/**
 * The backend has no JsonStringEnumConverter, so StockMovementType is sent on writes as its
 * numeric value (mirrors the products feature's PRODUCT_STATUS_VALUES trick). Reads come back as
 * strings because the read handler projects `.ToString()`.
 */
export const STOCK_MOVEMENT_TYPE_VALUES: Record<StockMovementType, number> = {
  Opening: 1,
  Receipt: 2,
  Issue: 3,
  Adjustment: 4,
  Transfer: 5,
};

export interface InventoryOverviewRow {
  productId: number;
  sku: string;
  name: string;
  onHand: number;
  reorderThreshold: number;
  isLowStock: boolean;
}

export interface StockMovement {
  id: number;
  type: StockMovementType;
  quantity: number;
  reason: string | null;
  occurredAtUtc: string;
  recordedByUserId: number;
}

export interface ProductStock {
  productId: number;
  sku: string;
  name: string;
  onHand: number;
  reorderThreshold: number;
  isLowStock: boolean;
  movements: StockMovement[];
}

export interface RecordMovementRequest {
  /** Numeric StockMovementType enum value — see {@link STOCK_MOVEMENT_TYPE_VALUES}. */
  type: number;
  quantity: number;
  reason: string | null;
}

export interface RecordMovementResponse {
  id: number;
  productId: number;
  type: StockMovementType;
  quantity: number;
  reason: string | null;
  occurredAtUtc: string;
  onHand: number;
}

export interface ReorderThresholdResponse {
  productId: number;
  reorderThreshold: number;
}

@Injectable({ providedIn: 'root' })
export class InventoryApi {
  private readonly http = inject(HttpClient);

  // --- Overview list (optional low-stock filter) ---------------------------
  readonly lowStockOnly = signal(false);

  readonly overview = httpResource<InventoryOverviewRow[]>(
    () => (this.lowStockOnly() ? '/api/inventory?lowStockOnly=true' : '/api/inventory'),
    { defaultValue: [] },
  );

  // --- Per-product stock (idle until a product is selected) ----------------
  readonly productId = signal<number | null>(null);

  readonly stock = httpResource<ProductStock>(() => {
    const id = this.productId();
    return id ? `/api/products/${id}/stock` : undefined;
  });

  // --- Mutations -----------------------------------------------------------

  recordMovement(productId: number, request: RecordMovementRequest) {
    return this.http.post<RecordMovementResponse>(
      `/api/products/${productId}/stock/movements`,
      request,
    );
  }

  setReorderThreshold(productId: number, reorderThreshold: number) {
    return this.http.put<ReorderThresholdResponse>(
      `/api/products/${productId}/reorder-threshold`,
      { reorderThreshold },
    );
  }
}
