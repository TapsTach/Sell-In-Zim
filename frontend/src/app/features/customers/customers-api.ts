import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';

// --- Models (mirror backend SaleInZim.Application/Features/Customers) ---------

export interface CustomerSummary {
  id: number;
  fullName: string;
  phone: string | null;
  email: string | null;
  isCreditCustomer: boolean;
}

/** A single past sale attached to a customer — projected from Sales once Module 05 lands. */
export interface PurchaseHistoryEntry {
  saleId: number;
  number: string;
  soldAtUtc: string;
  total: number;
}

export interface Customer {
  id: number;
  fullName: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  notes: string | null;
  isCreditCustomer: boolean;
  createdAtUtc: string;
  purchaseHistory: PurchaseHistoryEntry[];
}

export interface CreateCustomerRequest {
  fullName: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  notes: string | null;
  isCreditCustomer: boolean;
}

export interface UpdateCustomerRequest {
  fullName: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  notes: string | null;
  isCreditCustomer: boolean;
}

@Injectable({ providedIn: 'root' })
export class CustomersApi {
  private readonly http = inject(HttpClient);

  // --- List (server-side search) -------------------------------------------
  readonly search = signal('');

  readonly customers = httpResource<CustomerSummary[]>(
    () => {
      const search = this.search().trim();
      return search ? `/api/customers?search=${encodeURIComponent(search)}` : '/api/customers';
    },
    { defaultValue: [] },
  );

  // --- Detail (idle until a customer is selected) --------------------------
  readonly detailId = signal<number | null>(null);

  readonly detail = httpResource<Customer>(() => {
    const id = this.detailId();
    return id ? `/api/customers/${id}` : undefined;
  });

  // --- Mutations -----------------------------------------------------------

  create(request: CreateCustomerRequest) {
    return this.http.post<Customer>('/api/customers', request);
  }

  update(id: number, request: UpdateCustomerRequest) {
    return this.http.put<Customer>(`/api/customers/${id}`, request);
  }
}
