import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { CustomersStore } from './customers-store';

const BACK_OFFICE = ['Owner', 'Administrator', 'Manager'] as const;

@Component({
  selector: 'app-customer-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  templateUrl: './customer-list.html',
  styles: `
    .customer-link {
      color: var(--color-text-primary);
      text-decoration: none;
    }
    .customer-link:hover {
      text-decoration: underline;
    }
  `,
})
export class CustomerList {
  protected readonly store = inject(CustomersStore);
  private readonly auth = inject(AuthStore);

  protected readonly canManage = computed(() => {
    const role = this.auth.role();
    return role !== null && (BACK_OFFICE as readonly string[]).includes(role);
  });

  protected onSearch(event: Event): void {
    this.store.search.set((event.target as HTMLInputElement).value);
  }
}
