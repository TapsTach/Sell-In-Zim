import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { CustomersStore } from './customers-store';

const BACK_OFFICE = ['Owner', 'Administrator', 'Manager'] as const;

@Component({
  selector: 'app-customer-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './customer-detail.html',
})
export class CustomerDetail {
  protected readonly store = inject(CustomersStore);
  private readonly auth = inject(AuthStore);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly customer = this.store.detail;
  protected readonly loading = this.store.detailLoading;
  protected readonly error = this.store.detailError;

  protected readonly canManage = computed(() => {
    const role = this.auth.role();
    return role !== null && (BACK_OFFICE as readonly string[]).includes(role);
  });

  constructor() {
    const route = inject(ActivatedRoute);
    const params = toSignal(route.paramMap);
    effect(() => {
      const id = Number(params()?.get('id'));
      this.store.openDetail(Number.isInteger(id) && id > 0 ? id : null);
    });
    this.destroyRef.onDestroy(() => this.store.openDetail(null));
  }
}
