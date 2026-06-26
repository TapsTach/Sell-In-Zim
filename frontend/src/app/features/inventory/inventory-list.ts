import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { InventoryStore } from './inventory-store';

@Component({
  selector: 'app-inventory-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  templateUrl: './inventory-list.html',
  styles: `
    .product-link {
      color: var(--color-text-primary);
      text-decoration: none;
    }
    .product-link:hover {
      text-decoration: underline;
    }
    .pill-filter {
      cursor: pointer;
      border: 0.5px solid transparent;
      font: inherit;
    }
    .pill-filter:hover {
      border-color: var(--color-border-secondary);
    }
    tr.row-low td {
      background: var(--color-bg-danger-subtle, rgba(239, 68, 68, 0.06));
    }
  `,
})
export class InventoryList {
  protected readonly store = inject(InventoryStore);

  protected setLowStockOnly(value: boolean): void {
    this.store.lowStockOnly.set(value);
  }
}
