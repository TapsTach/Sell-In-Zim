import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

// --- Models (mirror backend SaleInZim.Application/Features/Products) ----------

export type ProductStatus = 'Active' | 'Inactive';

/**
 * The backend has no JsonStringEnumConverter, so ProductStatus is sent on writes as its numeric
 * value (mirrors the reference students feature's GENDER_VALUES trick). Reads come back as strings
 * because the read handler projects `.ToString()`.
 */
export const PRODUCT_STATUS_VALUES: Record<ProductStatus, number> = {
  Active: 1,
  Inactive: 2,
};

export interface ProductSummary {
  id: number;
  sku: string;
  name: string;
  brand: string | null;
  price: number;
  unitOfMeasure: string;
  status: ProductStatus;
  isMarketplaceVisible: boolean;
  categoryName: string | null;
}

export interface Product {
  id: number;
  sku: string;
  name: string;
  description: string | null;
  brand: string | null;
  categoryId: number | null;
  categoryName: string | null;
  price: number;
  unitOfMeasure: string;
  barcode: string | null;
  imageBlobReference: string | null;
  status: ProductStatus;
  isMarketplaceVisible: boolean;
  createdAtUtc: string;
}

export interface CreateProductRequest {
  sku: string;
  name: string;
  description: string | null;
  brand: string | null;
  categoryId: number | null;
  price: number;
  unitOfMeasure: string;
  barcode: string | null;
  /** Numeric ProductStatus enum value — see {@link PRODUCT_STATUS_VALUES}. */
  status: number;
  isMarketplaceVisible: boolean;
}

export interface UpdateProductRequest {
  sku: string;
  name: string;
  description: string | null;
  brand: string | null;
  categoryId: number | null;
  price: number;
  unitOfMeasure: string;
  barcode: string | null;
  /** Numeric ProductStatus enum value — see {@link PRODUCT_STATUS_VALUES}. */
  status: number;
  isMarketplaceVisible: boolean;
}

@Injectable({ providedIn: 'root' })
export class ProductsApi {
  private readonly http = inject(HttpClient);

  // --- List (server-side search + status filter) ---------------------------
  readonly search = signal('');
  readonly statusFilter = signal<ProductStatus | ''>('');

  readonly products = httpResource<ProductSummary[]>(
    () => {
      const params = new URLSearchParams();
      const search = this.search().trim();
      if (search) {
        params.set('search', search);
      }
      const status = this.statusFilter();
      if (status) {
        params.set('status', status);
      }
      const query = params.toString();
      return query ? `/api/products?${query}` : '/api/products';
    },
    { defaultValue: [] },
  );

  // --- Detail (idle until a product is selected) ---------------------------
  readonly detailId = signal<number | null>(null);

  readonly detail = httpResource<Product>(() => {
    const id = this.detailId();
    return id ? `/api/products/${id}` : undefined;
  });

  // --- Mutations -----------------------------------------------------------

  create(request: CreateProductRequest) {
    return this.http.post<Product>('/api/products', request);
  }

  update(id: number, request: UpdateProductRequest) {
    return this.http.put<Product>(`/api/products/${id}`, request);
  }

  setMarketplaceVisibility(id: number, isMarketplaceVisible: boolean) {
    return this.http.put<unknown>(`/api/products/${id}/marketplace-visibility`, {
      isMarketplaceVisible,
    });
  }
}
