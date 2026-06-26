import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CreateCustomerRequest,
  Customer,
  CustomersApi,
  UpdateCustomerRequest,
} from './customers-api';

/** Signal store for the customers feature: list filters, detail selection, mutations. */
@Injectable({ providedIn: 'root' })
export class CustomersStore {
  private readonly api = inject(CustomersApi);

  // --- List ------------------------------------------------------------------
  readonly search = this.api.search;
  readonly customers = computed(() => this.api.customers.value());
  readonly loading = computed(() => this.api.customers.isLoading());
  readonly error = computed(() => this.api.customers.error());
  readonly count = computed(() => this.customers().length);
  readonly creditCount = computed(
    () => this.customers().filter((c) => c.isCreditCustomer).length,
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
    this.api.customers.reload();
  }

  // --- Mutations (callers catch HttpErrorResponse and surface messages) -------

  async create(request: CreateCustomerRequest): Promise<Customer> {
    const response = await firstValueFrom(this.api.create(request));
    this.reloadList();
    return response;
  }

  async update(id: number, request: UpdateCustomerRequest): Promise<Customer> {
    const response = await firstValueFrom(this.api.update(id, request));
    this.reloadDetail();
    this.reloadList();
    return response;
  }
}
