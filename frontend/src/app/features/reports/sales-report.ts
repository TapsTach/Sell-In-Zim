import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { SalesPeriod } from './reports-api';
import { ReportsStore } from './reports-store';

const PERIODS: SalesPeriod[] = ['Daily', 'Weekly', 'Monthly'];

@Component({
  selector: 'app-sales-report',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DecimalPipe],
  templateUrl: './sales-report.html',
  styles: `
    .period-pills {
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
  `,
})
export class SalesReport {
  protected readonly store = inject(ReportsStore);
  protected readonly periods = PERIODS;
  protected readonly exporting = signal(false);

  protected setPeriod(period: SalesPeriod): void {
    this.store.salesPeriod.set(period);
  }

  protected onFrom(event: Event): void {
    this.store.salesFrom.set((event.target as HTMLInputElement).value);
  }

  protected onTo(event: Event): void {
    this.store.salesTo.set((event.target as HTMLInputElement).value);
  }

  protected async exportCsv(): Promise<void> {
    this.exporting.set(true);
    try {
      await this.store.downloadSalesCsv();
    } finally {
      this.exporting.set(false);
    }
  }
}
