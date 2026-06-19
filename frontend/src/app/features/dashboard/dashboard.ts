import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { ProductsStore } from '../products/products-store';

/**
 * A lightweight back-office landing dashboard. It rides on the same products httpResource the
 * catalogue uses, surfacing headline counts (total / marketplace-visible / active) as stat cards
 * with quick links into the products feature, and an empty state for a fresh catalogue.
 */
@Component({
  selector: 'app-dashboard',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DecimalPipe, RouterLink],
  templateUrl: './dashboard.html',
})
export class Dashboard {
  protected readonly store = inject(ProductsStore);
  protected readonly username = inject(AuthStore).username;
}
