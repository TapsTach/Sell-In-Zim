import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateSaleRequest,
  ReturnSaleResponse,
  SaleDetail,
  SalesApi,
} from './sales-api';

/** Signal store for the sales feature: list filters, detail selection, mutations. */
@Injectable({ providedIn: 'root' })
export class SalesStore {
  private readonly api = inject(SalesApi);

  // --- List ------------------------------------------------------------------
  readonly from = this.api.from;
  readonly to = this.api.to;
  readonly customerId = this.api.customerId;
  readonly statusFilter = this.api.statusFilter;
  readonly sales = computed(() => this.api.sales.value());
  readonly loading = computed(() => this.api.sales.isLoading());
  readonly error = computed(() => this.api.sales.error());
  readonly count = computed(() => this.sales().length);
  readonly completedCount = computed(
    () => this.sales().filter((s) => s.status === 'Completed').length,
  );

  // --- Detail ----------------------------------------------------------------
  readonly detail = computed(() => this.api.detail.value());
  readonly detailLoading = computed(() => this.api.detail.isLoading());
  readonly detailError = computed(() => this.api.detail.error());

  openDetail(id: number | null): void {
    this.api.detailId.set(id);
  }

  reloadDetail(): void {
    this.api.detail.reload();
  }

  reloadList(): void {
    this.api.sales.reload();
  }

  // --- POS product search ----------------------------------------------------
  readonly productSearch = this.api.productSearch;
  readonly productResults = computed(() => this.api.productResults.value());
  readonly productSearching = computed(() => this.api.productResults.isLoading());

  // --- Mutations (callers catch HttpErrorResponse and surface messages) -------

  async createSale(request: CreateSaleRequest): Promise<SaleDetail> {
    const response = await firstValueFrom(this.api.create(request));
    this.reloadList();
    return response;
  }

  async returnSale(id: number): Promise<ReturnSaleResponse> {
    const response = await firstValueFrom(this.api.returnSale(id));
    this.reloadDetail();
    this.reloadList();
    return response;
  }
}
