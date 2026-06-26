import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

// --- Models (mirror backend SaleInZim.Application/Features/Marketplace) --------

export type ProductStatus = 'Active' | 'Inactive';

/** A product row on the merchant marketplace-control screen. */
export interface MarketplaceControl {
  id: number;
  sku: string;
  name: string;
  brand: string | null;
  categoryName: string | null;
  price: number;
  unitOfMeasure: string;
  status: ProductStatus;
  isMarketplaceVisible: boolean;
  showPrice: boolean;
  showAvailability: boolean;
}

export interface SetMarketplaceListingRequest {
  isMarketplaceVisible: boolean;
  showPrice: boolean;
  showAvailability: boolean;
}

export interface BulkSetMarketplaceVisibilityRequest {
  productIds: number[];
  isMarketplaceVisible: boolean;
}

@Injectable({ providedIn: 'root' })
export class MarketplaceApi {
  private readonly http = inject(HttpClient);

  // --- List (server-side search) -------------------------------------------
  readonly search = signal('');

  readonly controls = httpResource<MarketplaceControl[]>(
    () => {
      const search = this.search().trim();
      return search
        ? `/api/products/marketplace-controls?search=${encodeURIComponent(search)}`
        : '/api/products/marketplace-controls';
    },
    { defaultValue: [] },
  );

  // --- Mutations -----------------------------------------------------------

  setListing(id: number, request: SetMarketplaceListingRequest) {
    return this.http.put<unknown>(`/api/products/${id}/marketplace-listing`, request);
  }

  bulkSetVisibility(request: BulkSetMarketplaceVisibilityRequest) {
    return this.http.put<unknown>('/api/products/marketplace-visibility/bulk', request);
  }
}
