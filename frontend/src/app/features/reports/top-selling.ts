import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { TopRankBy } from './reports-api';
import { ReportsStore } from './reports-store';

const RANK_BY: TopRankBy[] = ['Quantity', 'Revenue'];
const TOP_OPTIONS = [5, 10, 20];

@Component({
  selector: 'app-top-selling',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DecimalPipe],
  templateUrl: './top-selling.html',
  styles: `
    .rank-pills {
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
export class TopSelling {
  protected readonly store = inject(ReportsStore);
  protected readonly rankByOptions = RANK_BY;
  protected readonly topOptions = TOP_OPTIONS;

  protected setRankBy(rankBy: TopRankBy): void {
    this.store.topRankBy.set(rankBy);
  }

  protected onTop(event: Event): void {
    this.store.topCount.set(Number((event.target as HTMLSelectElement).value));
  }

  protected onFrom(event: Event): void {
    this.store.topFrom.set((event.target as HTMLInputElement).value);
  }

  protected onTo(event: Event): void {
    this.store.topTo.set((event.target as HTMLInputElement).value);
  }
}
