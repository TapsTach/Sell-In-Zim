import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateProductRequest,
  Product,
  ProductsApi,
  UpdateProductRequest,
} from './products-api';

/** Signal store for the products feature: list filters, detail selection, mutations. */
@Injectable({ providedIn: 'root' })
export class ProductsStore {
  private readonly api = inject(ProductsApi);

  // --- List ------------------------------------------------------------------
  readonly search = this.api.search;
  readonly statusFilter = this.api.statusFilter;
  readonly products = computed(() => this.api.products.value());
  readonly loading = computed(() => this.api.products.isLoading());
  readonly error = computed(() => this.api.products.error());
  readonly count = computed(() => this.products().length);
  readonly marketplaceCount = computed(
    () => this.products().filter((p) => p.isMarketplaceVisible).length,
  );
  readonly activeCount = computed(
    () => this.products().filter((p) => p.status === 'Active').length,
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
    this.api.products.reload();
  }

  // --- Mutations (callers catch HttpErrorResponse and surface messages) -------

  async create(request: CreateProductRequest): Promise<Product> {
    const response = await firstValueFrom(this.api.create(request));
    this.reloadList();
    return response;
  }

  async update(id: number, request: UpdateProductRequest): Promise<Product> {
    const response = await firstValueFrom(this.api.update(id, request));
    this.reloadDetail();
    this.reloadList();
    return response;
  }

  async setMarketplaceVisibility(id: number, isMarketplaceVisible: boolean): Promise<void> {
    await firstValueFrom(this.api.setMarketplaceVisibility(id, isMarketplaceVisible));
    this.reloadDetail();
    this.reloadList();
  }
}
