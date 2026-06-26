import { DatePipe } from '@angular/common';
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
import { FormField, form, min, required } from '@angular/forms/signals';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  RecordMovementRequest,
  STOCK_MOVEMENT_TYPE_VALUES,
  StockMovementType,
} from './inventory-api';
import { InventoryStore } from './inventory-store';

/** Movement types the user can record from this screen (Opening/Transfer are system-driven). */
const MOVEMENT_TYPES: StockMovementType[] = ['Receipt', 'Issue', 'Adjustment'];

interface MovementFormModel {
  type: StockMovementType;
  quantity: number;
  reason: string;
}

interface ThresholdFormModel {
  threshold: number;
}

@Component({
  selector: 'app-product-stock',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, RouterLink, FormField],
  templateUrl: './product-stock.html',
})
export class ProductStock {
  protected readonly store = inject(InventoryStore);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly stock = this.store.stock;
  protected readonly loading = this.store.stockLoading;
  protected readonly error = this.store.stockError;

  protected readonly movementTypes = MOVEMENT_TYPES;

  // --- Record movement form --------------------------------------------------
  protected readonly recordSaving = signal(false);
  protected readonly recordError = signal<string | null>(null);
  protected readonly recordSuccess = signal(false);

  private readonly movementModel = signal<MovementFormModel>({
    type: 'Receipt',
    quantity: 0,
    reason: '',
  });

  protected readonly movementForm = form(this.movementModel, (p) => {
    required(p.type, { message: 'Movement type is required' });
  });

  // --- Reorder threshold form ------------------------------------------------
  protected readonly thresholdSaving = signal(false);
  protected readonly thresholdError = signal<string | null>(null);
  protected readonly thresholdSuccess = signal(false);

  private readonly thresholdModel = signal<ThresholdFormModel>({ threshold: 0 });

  protected readonly thresholdForm = form(this.thresholdModel, (p) => {
    min(p.threshold, 0, { message: 'Reorder threshold cannot be negative' });
  });

  private readonly productId = computed(() => this.stock()?.productId ?? null);

  constructor() {
    const route = inject(ActivatedRoute);
    const params = toSignal(route.paramMap);
    effect(() => {
      const id = Number(params()?.get('id'));
      this.store.openStock(Number.isInteger(id) && id > 0 ? id : null);
    });

    // Keep the threshold form seeded with the current value once stock loads.
    effect(() => {
      const current = this.stock();
      if (current) {
        this.thresholdModel.set({ threshold: current.reorderThreshold });
      }
    });

    this.destroyRef.onDestroy(() => this.store.openStock(null));
  }

  protected async recordMovement(event: Event): Promise<void> {
    event.preventDefault();
    this.movementForm().markAsTouched();
    if (this.movementForm().invalid()) {
      return;
    }

    const id = this.productId();
    if (id === null) {
      return;
    }

    const m = this.movementModel();
    if (m.quantity === 0) {
      this.recordError.set('Quantity must not be zero.');
      this.recordSuccess.set(false);
      return;
    }

    // Sign convention: Issue removes stock, Receipt/Opening add, Adjustment is taken as typed.
    let quantity: number;
    if (m.type === 'Issue') {
      quantity = -Math.abs(m.quantity);
    } else if (m.type === 'Adjustment') {
      quantity = m.quantity;
    } else {
      quantity = Math.abs(m.quantity);
    }

    const request: RecordMovementRequest = {
      type: STOCK_MOVEMENT_TYPE_VALUES[m.type],
      quantity,
      reason: m.reason.trim() || null,
    };

    this.recordSaving.set(true);
    this.recordError.set(null);
    this.recordSuccess.set(false);
    try {
      await this.store.recordMovement(id, request);
      this.movementModel.update((model) => ({ ...model, quantity: 0, reason: '' }));
      this.recordSuccess.set(true);
    } catch (err) {
      this.recordError.set(this.errorMessage(err, 'Could not record the movement.'));
    } finally {
      this.recordSaving.set(false);
    }
  }

  protected async saveThreshold(event: Event): Promise<void> {
    event.preventDefault();
    this.thresholdForm().markAsTouched();
    if (this.thresholdForm().invalid()) {
      return;
    }

    const id = this.productId();
    if (id === null) {
      return;
    }

    this.thresholdSaving.set(true);
    this.thresholdError.set(null);
    this.thresholdSuccess.set(false);
    try {
      await this.store.setReorderThreshold(id, this.thresholdModel().threshold);
      this.thresholdSuccess.set(true);
    } catch (err) {
      this.thresholdError.set(this.errorMessage(err, 'Could not update the reorder threshold.'));
    } finally {
      this.thresholdSaving.set(false);
    }
  }

  private errorMessage(err: unknown, fallback: string): string {
    if (err instanceof HttpErrorResponse && typeof err.error === 'string' && err.error.trim()) {
      return err.error;
    }
    return fallback;
  }
}
