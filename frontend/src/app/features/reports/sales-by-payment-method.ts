import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ReportsStore } from './reports-store';

@Component({
  selector: 'app-sales-by-payment-method',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DecimalPipe],
  templateUrl: './sales-by-payment-method.html',
})
export class SalesByPaymentMethod {
  protected readonly store = inject(ReportsStore);

  protected onFrom(event: Event): void {
    this.store.paymentFrom.set((event.target as HTMLInputElement).value);
  }

  protected onTo(event: Event): void {
    this.store.paymentTo.set((event.target as HTMLInputElement).value);
  }
}
