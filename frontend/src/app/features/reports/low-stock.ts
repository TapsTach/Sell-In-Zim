import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ReportsStore } from './reports-store';

@Component({
  selector: 'app-low-stock',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DecimalPipe],
  templateUrl: './low-stock.html',
})
export class LowStock {
  protected readonly store = inject(ReportsStore);
}
