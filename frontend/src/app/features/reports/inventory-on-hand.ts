import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ReportsStore } from './reports-store';

@Component({
  selector: 'app-inventory-on-hand',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DecimalPipe],
  templateUrl: './inventory-on-hand.html',
})
export class InventoryOnHand {
  protected readonly store = inject(ReportsStore);
  protected readonly exporting = signal(false);

  protected async exportCsv(): Promise<void> {
    this.exporting.set(true);
    try {
      await this.store.downloadInventoryCsv();
    } finally {
      this.exporting.set(false);
    }
  }
}
