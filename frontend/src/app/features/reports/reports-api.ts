import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

// --- Models (mirror backend SaleInZim.Application/Features/Reports) -----------

export type SalesPeriod = 'Daily' | 'Weekly' | 'Monthly';
export type TopRankBy = 'Quantity' | 'Revenue';

export interface SalesReportBucket {
  period: string;
  count: number;
  gross: number;
  discount: number;
  tax: number;
  net: number;
}

export interface SalesReport {
  buckets: SalesReportBucket[];
  totalCount: number;
  totalGross: number;
  totalDiscount: number;
  totalTax: number;
  totalNet: number;
}

export interface SalesByPaymentMethodRow {
  method: string;
  count: number;
  amount: number;
}

export interface SalesByPaymentMethodReport {
  rows: SalesByPaymentMethodRow[];
  totalAmount: number;
}

export interface InventoryOnHandRow {
  productId: number;
  sku: string;
  name: string;
  price: number;
  onHand: number;
  valuation: number;
}

export interface InventoryOnHandReport {
  rows: InventoryOnHandRow[];
  totalValuation: number;
}

export interface LowStockRow {
  productId: number;
  sku: string;
  name: string;
  onHand: number;
  reorderThreshold: number;
}

export interface TopSellingRow {
  productId: number;
  sku: string;
  name: string;
  quantitySold: number;
  revenue: number;
}

/** Triggers a browser download of a blob under the given filename. */
function saveBlob(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = filename;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}

@Injectable({ providedIn: 'root' })
export class ReportsApi {
  private readonly http = inject(HttpClient);

  // --- Sales report (period + date range) ----------------------------------
  readonly salesPeriod = signal<SalesPeriod>('Daily');
  readonly salesFrom = signal('');
  readonly salesTo = signal('');

  readonly sales = httpResource<SalesReport>(() => `/api/reports/sales?${this.salesQuery()}`, {
    defaultValue: {
      buckets: [],
      totalCount: 0,
      totalGross: 0,
      totalDiscount: 0,
      totalTax: 0,
      totalNet: 0,
    },
  });

  private salesQuery(): string {
    const params = new URLSearchParams();
    params.set('period', this.salesPeriod());
    const from = this.salesFrom().trim();
    if (from) {
      params.set('from', from);
    }
    const to = this.salesTo().trim();
    if (to) {
      params.set('to', to);
    }
    return params.toString();
  }

  // --- Sales by payment method (date range) ---------------------------------
  readonly paymentFrom = signal('');
  readonly paymentTo = signal('');

  readonly salesByPaymentMethod = httpResource<SalesByPaymentMethodReport>(
    () => {
      const params = new URLSearchParams();
      const from = this.paymentFrom().trim();
      if (from) {
        params.set('from', from);
      }
      const to = this.paymentTo().trim();
      if (to) {
        params.set('to', to);
      }
      const query = params.toString();
      return query
        ? `/api/reports/sales-by-payment-method?${query}`
        : '/api/reports/sales-by-payment-method';
    },
    { defaultValue: { rows: [], totalAmount: 0 } },
  );

  // --- Inventory on hand (no params) ----------------------------------------
  readonly inventoryOnHand = httpResource<InventoryOnHandReport>(
    () => '/api/reports/inventory-on-hand',
    { defaultValue: { rows: [], totalValuation: 0 } },
  );

  // --- Low stock (no params, array) -----------------------------------------
  readonly lowStock = httpResource<LowStockRow[]>(() => '/api/reports/low-stock', {
    defaultValue: [],
  });

  // --- Top selling (rankBy + top + date range) ------------------------------
  readonly topRankBy = signal<TopRankBy>('Quantity');
  readonly topCount = signal(10);
  readonly topFrom = signal('');
  readonly topTo = signal('');

  readonly topSelling = httpResource<TopSellingRow[]>(
    () => {
      const params = new URLSearchParams();
      params.set('rankBy', this.topRankBy());
      params.set('top', String(this.topCount()));
      const from = this.topFrom().trim();
      if (from) {
        params.set('from', from);
      }
      const to = this.topTo().trim();
      if (to) {
        params.set('to', to);
      }
      return `/api/reports/top-selling?${params.toString()}`;
    },
    { defaultValue: [] },
  );

  // --- CSV exports ----------------------------------------------------------
  // Auth is bearer-token via the interceptor, so a plain <a href> would not carry the header.
  // We fetch the CSV as a blob through HttpClient (so the interceptor attaches the token) and
  // trigger a download from an object URL.

  async downloadSalesCsv(): Promise<void> {
    const url = `/api/reports/sales/export.csv?${this.salesQuery()}`;
    const blob = await firstValueFrom(this.http.get(url, { responseType: 'blob' }));
    saveBlob(blob, 'sales-report.csv');
  }

  async downloadInventoryCsv(): Promise<void> {
    const blob = await firstValueFrom(
      this.http.get('/api/reports/inventory-on-hand/export.csv', { responseType: 'blob' }),
    );
    saveBlob(blob, 'inventory-on-hand.csv');
  }
}
