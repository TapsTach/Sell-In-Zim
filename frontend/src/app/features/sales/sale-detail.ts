import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { SalesStore } from './sales-store';

@Component({
  selector: 'app-sale-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './sale-detail.html',
})
export class SaleDetail {
  protected readonly store = inject(SalesStore);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly sale = this.store.detail;
  protected readonly loading = this.store.detailLoading;
  protected readonly error = this.store.detailError;

  protected readonly canReturn = computed(() => this.sale()?.status === 'Completed');

  // --- Return action (inline banner confirmation, never window.confirm) ------
  protected readonly confirmReturn = signal(false);
  protected readonly returning = signal(false);
  protected readonly returnError = signal<string | null>(null);

  constructor() {
    const route = inject(ActivatedRoute);
    const params = toSignal(route.paramMap);
    effect(() => {
      const id = Number(params()?.get('id'));
      this.store.openDetail(Number.isInteger(id) && id > 0 ? id : null);
    });
    this.destroyRef.onDestroy(() => this.store.openDetail(null));
  }

  protected askReturn(): void {
    this.returnError.set(null);
    this.confirmReturn.set(true);
  }

  protected cancelReturn(): void {
    this.confirmReturn.set(false);
  }

  protected async doReturn(): Promise<void> {
    const sale = this.sale();
    if (!sale || this.returning()) {
      return;
    }

    this.returning.set(true);
    this.returnError.set(null);
    try {
      await this.store.returnSale(sale.id);
      this.confirmReturn.set(false);
    } catch (err) {
      this.returnError.set(this.errorMessage(err, 'Could not return this sale.'));
    } finally {
      this.returning.set(false);
    }
  }

  protected statusPill(status: string): string {
    return status === 'Completed' ? 'pill pill-success' : 'pill pill-muted';
  }

  private errorMessage(err: unknown, fallback: string): string {
    if (err instanceof HttpErrorResponse && typeof err.error === 'string' && err.error.trim()) {
      return err.error;
    }
    return fallback;
  }
}
