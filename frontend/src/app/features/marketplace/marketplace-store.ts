import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  MarketplaceApi,
  MarketplaceControl,
  SetMarketplaceListingRequest,
} from './marketplace-api';

/** Signal store for the marketplace-control feature: list, per-product flags, bulk visibility. */
@Injectable({ providedIn: 'root' })
export class MarketplaceStore {
  private readonly api = inject(MarketplaceApi);

  // --- List ------------------------------------------------------------------
  readonly search = this.api.search;
  readonly controls = computed(() => this.api.controls.value());
  readonly loading = computed(() => this.api.controls.isLoading());
  readonly error = computed(() => this.api.controls.error());
  readonly count = computed(() => this.controls().length);
  readonly publishedCount = computed(
    () => this.controls().filter((c) => c.isMarketplaceVisible).length,
  );

  reloadList(): void {
    this.api.controls.reload();
  }

  // --- Mutations (callers catch HttpErrorResponse and surface messages) -------

  async setListing(id: number, request: SetMarketplaceListingRequest): Promise<void> {
    await firstValueFrom(this.api.setListing(id, request));
    this.reloadList();
  }

  /** Toggle a single product flag, sending the full current listing state. */
  async toggleFlag(
    product: MarketplaceControl,
    flag: 'isMarketplaceVisible' | 'showPrice' | 'showAvailability',
  ): Promise<void> {
    await this.setListing(product.id, {
      isMarketplaceVisible:
        flag === 'isMarketplaceVisible' ? !product.isMarketplaceVisible : product.isMarketplaceVisible,
      showPrice: flag === 'showPrice' ? !product.showPrice : product.showPrice,
      showAvailability:
        flag === 'showAvailability' ? !product.showAvailability : product.showAvailability,
    });
  }

  async bulkSetVisibility(productIds: number[], isMarketplaceVisible: boolean): Promise<void> {
    await firstValueFrom(this.api.bulkSetVisibility({ productIds, isMarketplaceVisible }));
    this.reloadList();
  }
}
