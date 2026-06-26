import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import {
  CreateCustomerRequest,
  UpdateCustomerRequest,
} from './customers-api';
import { CustomersStore } from './customers-store';

interface CustomerFormModel {
  fullName: string;
  phone: string;
  email: string;
  address: string;
  notes: string;
  isCreditCustomer: boolean;
}

@Component({
  selector: 'app-customer-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField],
  templateUrl: './customer-form.html',
})
export class CustomerForm {
  private readonly store = inject(CustomersStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly params = toSignal(this.route.paramMap);

  /** The id being edited, or null in create mode. */
  protected readonly editId = computed<number | null>(() => {
    const id = Number(this.params()?.get('id'));
    return Number.isInteger(id) && id > 0 ? id : null;
  });

  protected readonly isEdit = computed(() => this.editId() !== null);

  protected readonly saving = signal(false);
  protected readonly saveError = signal<string | null>(null);

  private readonly model = signal<CustomerFormModel>({
    fullName: '',
    phone: '',
    email: '',
    address: '',
    notes: '',
    isCreditCustomer: false,
  });

  protected readonly f = form(this.model, (p) => {
    required(p.fullName, { message: 'Full name is required' });
  });

  constructor() {
    // In edit mode, load the customer and pre-fill the form once it arrives.
    effect(() => {
      this.store.openDetail(this.editId());
    });
    effect(() => {
      const customer = this.store.detail();
      if (this.isEdit() && customer) {
        this.model.set({
          fullName: customer.fullName,
          phone: customer.phone ?? '',
          email: customer.email ?? '',
          address: customer.address ?? '',
          notes: customer.notes ?? '',
          isCreditCustomer: customer.isCreditCustomer,
        });
      }
    });
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    this.f().markAsTouched();
    if (this.f().invalid()) {
      return;
    }

    const m = this.model();
    const request: CreateCustomerRequest & UpdateCustomerRequest = {
      fullName: m.fullName.trim(),
      phone: m.phone.trim() || null,
      email: m.email.trim() || null,
      address: m.address.trim() || null,
      notes: m.notes.trim() || null,
      isCreditCustomer: m.isCreditCustomer,
    };

    this.saving.set(true);
    this.saveError.set(null);
    try {
      const id = this.editId();
      const saved = id
        ? await this.store.update(id, request)
        : await this.store.create(request);
      await this.router.navigate(['/customers', saved.id]);
    } catch {
      this.saveError.set('Could not save the customer. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  protected cancel(): void {
    const id = this.editId();
    void this.router.navigate(id ? ['/customers', id] : ['/customers']);
  }
}
