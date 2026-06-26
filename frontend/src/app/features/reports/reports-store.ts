import { Injectable, computed, inject } from '@angular/core';
import { ReportsApi } from './reports-api';

/** Signal store for the reports feature: report values, params, and CSV downloads. */
@Injectable({ providedIn: 'root' })
export class ReportsStore {
  private readonly api = inject(ReportsApi);

  // --- Sales report ----------------------------------------------------------
  readonly salesPeriod = this.api.salesPeriod;
  readonly salesFrom = this.api.salesFrom;
  readonly salesTo = this.api.salesTo;
  readonly sales = computed(() => this.api.sales.value());
  readonly salesLoading = computed(() => this.api.sales.isLoading());
  readonly salesError = computed(() => this.api.sales.error());

  // --- Sales by payment method -----------------------------------------------
  readonly paymentFrom = this.api.paymentFrom;
  readonly paymentTo = this.api.paymentTo;
  readonly salesByPaymentMethod = computed(() => this.api.salesByPaymentMethod.value());
  readonly paymentLoading = computed(() => this.api.salesByPaymentMethod.isLoading());
  readonly paymentError = computed(() => this.api.salesByPaymentMethod.error());

  // --- Inventory on hand -----------------------------------------------------
  readonly inventoryOnHand = computed(() => this.api.inventoryOnHand.value());
  readonly inventoryLoading = computed(() => this.api.inventoryOnHand.isLoading());
  readonly inventoryError = computed(() => this.api.inventoryOnHand.error());

  // --- Low stock -------------------------------------------------------------
  readonly lowStock = computed(() => this.api.lowStock.value());
  readonly lowStockLoading = computed(() => this.api.lowStock.isLoading());
  readonly lowStockError = computed(() => this.api.lowStock.error());
  readonly lowStockCount = computed(() => this.lowStock().length);

  // --- Top selling -----------------------------------------------------------
  readonly topRankBy = this.api.topRankBy;
  readonly topCount = this.api.topCount;
  readonly topFrom = this.api.topFrom;
  readonly topTo = this.api.topTo;
  readonly topSelling = computed(() => this.api.topSelling.value());
  readonly topLoading = computed(() => this.api.topSelling.isLoading());
  readonly topError = computed(() => this.api.topSelling.error());

  // --- CSV exports -----------------------------------------------------------

  downloadSalesCsv(): Promise<void> {
    return this.api.downloadSalesCsv();
  }

  downloadInventoryCsv(): Promise<void> {
    return this.api.downloadInventoryCsv();
  }
}
