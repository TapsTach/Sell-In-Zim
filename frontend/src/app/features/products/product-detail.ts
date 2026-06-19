import { CurrencyPipe, DatePipe } from '@angular/common';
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
import { AuthStore } from '../../core/auth/auth-store';
import { ProductStatus } from './products-api';
import { ProductsStore } from './products-store';

const BACK_OFFICE = ['Owner', 'Administrator', 'Manager'] as const;

@Component({
  selector: 'app-product-detail',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './product-detail.html',
})
export class ProductDetail {
  protected readonly store = inject(ProductsStore);
  private readonly auth = inject(AuthStore);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly product = this.store.detail;
  protected readonly loading = this.store.detailLoading;
  protected readonly error = this.store.detailError;

  protected readonly togglingMarketplace = signal(false);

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

  protected statusPill(status: ProductStatus): string {
    return status === 'Active' ? 'pill pill-success' : 'pill pill-muted';
  }

  protected async toggleMarketplace(): Promise<void> {
    const product = this.product();
    if (!product) {
      return;
    }
    this.togglingMarketplace.set(true);
    try {
      await this.store.setMarketplaceVisibility(product.id, !product.isMarketplaceVisible);
    } finally {
      this.togglingMarketplace.set(false);
    }
  }
}
