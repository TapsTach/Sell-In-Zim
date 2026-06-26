import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe } from '@angular/common';
import { MarketplaceControl } from './marketplace-api';
import { MarketplaceStore } from './marketplace-store';

type Flag = 'isMarketplaceVisible' | 'showPrice' | 'showAvailability';

@Component({
  selector: 'app-marketplace-controls',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe],
  templateUrl: './marketplace-controls.html',
  styles: `
    .toggle {
      cursor: pointer;
      border: 0.5px solid transparent;
      font: inherit;
    }
    .toggle:hover {
      border-color: var(--color-border-secondary);
    }
    .row-select {
      width: 16px;
      height: 16px;
      cursor: pointer;
    }
  `,
})
export class MarketplaceControls {
  protected readonly store = inject(MarketplaceStore);

  /** Ids selected for the bulk publish/hide action. */
  protected readonly selected = signal<ReadonlySet<number>>(new Set());

  protected readonly serverError = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);

  protected readonly selectedCount = computed(() => this.selected().size);
  protected readonly allSelected = computed(() => {
    const rows = this.store.controls();
    return rows.length > 0 && rows.every((r) => this.selected().has(r.id));
  });

  protected onSearch(event: Event): void {
    this.store.search.set((event.target as HTMLInputElement).value);
  }

  protected isSelected(id: number): boolean {
    return this.selected().has(id);
  }

  protected toggleSelected(id: number): void {
    const next = new Set(this.selected());
    if (next.has(id)) {
      next.delete(id);
    } else {
      next.add(id);
    }
    this.selected.set(next);
  }

  protected toggleSelectAll(): void {
    if (this.allSelected()) {
      this.selected.set(new Set());
    } else {
      this.selected.set(new Set(this.store.controls().map((r) => r.id)));
    }
  }

  protected async toggleFlag(product: MarketplaceControl, flag: Flag): Promise<void> {
    this.serverError.set(null);
    this.notice.set(null);
    try {
      await this.store.toggleFlag(product, flag);
    } catch (error) {
      this.serverError.set(this.messageFor(error));
    }
  }

  protected async bulkSetVisibility(isMarketplaceVisible: boolean): Promise<void> {
    this.serverError.set(null);
    this.notice.set(null);
    const ids = [...this.selected()];
    if (ids.length === 0) {
      return;
    }
    try {
      await this.store.bulkSetVisibility(ids, isMarketplaceVisible);
      this.selected.set(new Set());
      this.notice.set(
        `${ids.length} product${ids.length === 1 ? '' : 's'} ${isMarketplaceVisible ? 'published' : 'hidden'}.`,
      );
    } catch (error) {
      this.serverError.set(this.messageFor(error));
    }
  }

  private messageFor(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error?.detail === 'string') {
      return error.error.detail;
    }
    return 'Something went wrong updating the marketplace listing. Please try again.';
  }
}
