import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SaleStatus } from './sales-api';
import { SalesStore } from './sales-store';

const STATUS_FILTERS: { label: string; value: SaleStatus | '' }[] = [
  { label: 'All', value: '' },
  { label: 'Completed', value: 'Completed' },
  { label: 'Returned', value: 'Returned' },
];

@Component({
  selector: 'app-sales-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './sales-list.html',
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
    .sale-link {
      color: var(--color-text-primary);
      text-decoration: none;
    }
    .sale-link:hover {
      text-decoration: underline;
    }
  `,
})
export class SalesList {
  protected readonly store = inject(SalesStore);
  protected readonly statusFilters = STATUS_FILTERS;

  protected onFrom(event: Event): void {
    this.store.from.set((event.target as HTMLInputElement).value);
  }

  protected onTo(event: Event): void {
    this.store.to.set((event.target as HTMLInputElement).value);
  }

  protected setStatus(value: SaleStatus | ''): void {
    this.store.statusFilter.set(value);
  }

  protected statusPill(status: SaleStatus): string {
    return status === 'Completed' ? 'pill pill-success' : 'pill pill-muted';
  }
}
