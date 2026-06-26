import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { ProductSummary } from '../products/products-api';

// --- Models (mirror backend SaleInZim.Application/Features/Sales) -------------

export type PaymentMethod = 'Cash' | 'Card' | 'MobileMoney' | 'BankTransfer' | 'Credit';

export type SaleStatus = 'Completed' | 'Returned';

/**
 * The backend has no JsonStringEnumConverter, so PaymentMethod is sent on writes as its numeric
 * value (mirrors the products feature's PRODUCT_STATUS_VALUES trick). Reads come back as strings
 * because the read handler projects `.ToString()`.
 */
export const PAYMENT_METHOD_VALUES: Record<PaymentMethod, number> = {
  Cash: 1,
  Card: 2,
  MobileMoney: 3,
  BankTransfer: 4,
  Credit: 5,
};

/** Numeric SaleStatus enum values — reads come back as strings. */
export const SALE_STATUS: Record<SaleStatus, number> = {
  Completed: 1,
  Returned: 2,
};

export interface SaleSummary {
  id: number;
  number: string;
  soldAtUtc: string;
  cashierUserId: number;
  customerId: number | null;
  customerName: string | null;
  total: number;
  status: SaleStatus;
}

export interface SaleLine {
  id: number;
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface SalePayment {
  id: number;
  method: PaymentMethod;
  amount: number;
}

export interface SaleDetail {
  id: number;
  number: string;
  soldAtUtc: string;
  cashierUserId: number;
  customerId: number | null;
  customerName: string | null;
  subtotal: number;
  discount: number;
  tax: number;
  total: number;
  status: SaleStatus;
  lines: SaleLine[];
  payments: SalePayment[];
}

export interface CreateSaleLineRequest {
  productId: number;
  quantity: number;
  /** Null lets the backend fall back to the catalogue price. */
  unitPrice: number | null;
  lineDiscount: number;
}

export interface CreateSalePaymentRequest {
  /** Numeric PaymentMethod enum value — see {@link PAYMENT_METHOD_VALUES}. */
  method: number;
  amount: number;
}

export interface CreateSaleRequest {
  customerId: number | null;
  lines: CreateSaleLineRequest[];
  discount: number;
  tax: number;
  payments: CreateSalePaymentRequest[];
}

export interface ReturnSaleResponse {
  id: number;
  number: string;
  status: SaleStatus;
}

@Injectable({ providedIn: 'root' })
export class SalesApi {
  private readonly http = inject(HttpClient);

  // --- List (server-side date range + customer + status filter) ------------
  readonly from = signal('');
  readonly to = signal('');
  readonly customerId = signal<number | null>(null);
  readonly statusFilter = signal<SaleStatus | ''>('');

  readonly sales = httpResource<SaleSummary[]>(
    () => {
      const params = new URLSearchParams();
      const from = this.from().trim();
      if (from) {
        params.set('from', from);
      }
      const to = this.to().trim();
      if (to) {
        params.set('to', to);
      }
      const customerId = this.customerId();
      if (customerId) {
        params.set('customerId', String(customerId));
      }
      const status = this.statusFilter();
      if (status) {
        params.set('status', status);
      }
      const query = params.toString();
      return query ? `/api/sales?${query}` : '/api/sales';
    },
    { defaultValue: [] },
  );

  // --- Detail (idle until a sale is selected) ------------------------------
  readonly detailId = signal<number | null>(null);

  readonly detail = httpResource<SaleDetail>(() => {
    const id = this.detailId();
    return id ? `/api/sales/${id}` : undefined;
  });

  // --- Product search for the POS (idle until a term is typed) -------------
  readonly productSearch = signal('');

  readonly productResults = httpResource<ProductSummary[]>(
    () => {
      const search = this.productSearch().trim();
      return search ? `/api/products?search=${encodeURIComponent(search)}` : undefined;
    },
    { defaultValue: [] },
  );

  // --- Mutations -----------------------------------------------------------

  create(request: CreateSaleRequest) {
    return this.http.post<SaleDetail>('/api/sales', request);
  }

  returnSale(id: number) {
    return this.http.post<ReturnSaleResponse>(`/api/sales/${id}/return`, {});
  }
}
