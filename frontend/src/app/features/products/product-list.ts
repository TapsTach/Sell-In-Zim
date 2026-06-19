import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { ProductStatus } from './products-api';
import { ProductsStore } from './products-store';

const STATUS_FILTERS: { label: string; value: ProductStatus | '' }[] = [
  { label: 'All', value: '' },
  { label: 'Active', value: 'Active' },
  { label: 'Inactive', value: 'Inactive' },
];

const BACK_OFFICE = ['Owner', 'Administrator', 'Manager'] as const;

@Component({
  selector: 'app-product-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, RouterLink],
  templateUrl: './product-list.html',
  styles: `
    .status-pills {
      display: flex;
      gap: 6px;
      flex-wrap: wrap;
      align-items: center;
    }
    .pill-filter {
      cursor: pointer;
      border: 0.5px solid transparent;
      font: inherit;
    }
    .pill-filter:not(.pill-brand):hover {
      border-color: var(--color-border-secondary);
    }
    .product-link {
      color: var(--color-text-primary);
      text-decoration: none;
    }
    .product-link:hover {
      text-decoration: underline;
    }
  `,
})
export class ProductList {
  protected readonly store = inject(ProductsStore);
  private readonly auth = inject(AuthStore);
  protected readonly statusFilters = STATUS_FILTERS;
  protected readonly canManage = computed(() => {
    const role = this.auth.role();
    return role !== null && (BACK_OFFICE as readonly string[]).includes(role);
  });

  protected onSearch(event: Event): void {
    this.store.search.set((event.target as HTMLInputElement).value);
  }

  protected setStatus(value: ProductStatus | ''): void {
    this.store.statusFilter.set(value);
  }

  protected statusPill(status: ProductStatus): string {
    return status === 'Active' ? 'pill pill-success' : 'pill pill-muted';
  }
}
