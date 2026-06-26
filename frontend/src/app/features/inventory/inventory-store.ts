import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  InventoryApi,
  RecordMovementRequest,
  RecordMovementResponse,
} from './inventory-api';

/** Signal store for the inventory feature: overview filter, per-product stock, mutations. */
@Injectable({ providedIn: 'root' })
export class InventoryStore {
  private readonly api = inject(InventoryApi);

  // --- Overview --------------------------------------------------------------
  readonly lowStockOnly = this.api.lowStockOnly;
  readonly rows = computed(() => this.api.overview.value());
  readonly loading = computed(() => this.api.overview.isLoading());
  readonly error = computed(() => this.api.overview.error());
  readonly lowStockCount = computed(
    () => this.rows().filter((r) => r.isLowStock).length,
  );

  // --- Per-product stock -----------------------------------------------------
  readonly stock = computed(() => this.api.stock.value());
  readonly stockLoading = computed(() => this.api.stock.isLoading());
  readonly stockError = computed(() => this.api.stock.error());

  openStock(id: number | null): void {
    this.api.productId.set(id);
  }

  reloadStock(): void {
    this.api.stock.reload();
  }

  reloadOverview(): void {
    this.api.overview.reload();
  }

  // --- Mutations (callers catch HttpErrorResponse and surface messages) -------

  async recordMovement(
    productId: number,
    request: RecordMovementRequest,
  ): Promise<RecordMovementResponse> {
    const response = await firstValueFrom(this.api.recordMovement(productId, request));
    this.reloadStock();
    this.reloadOverview();
    return response;
  }

  async setReorderThreshold(productId: number, reorderThreshold: number): Promise<void> {
    await firstValueFrom(this.api.setReorderThreshold(productId, reorderThreshold));
    this.reloadStock();
    this.reloadOverview();
  }
}
