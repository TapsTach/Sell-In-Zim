import { ChangeDetectionStrategy, Component, effect, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { firstValueFrom } from 'rxjs';
import { BusinessApi, UpdateBusinessProfileRequest } from '../../core/business/business-api';

interface BusinessFormModel {
  name: string;
  category: string;
  address: string;
  contactEmail: string;
  contactPhone: string;
}

@Component({
  selector: 'app-business-profile',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField],
  templateUrl: './business-profile.html',
})
export class BusinessProfileComponent {
  private readonly api = inject(BusinessApi);

  protected readonly profile = this.api.profile;
  protected readonly loading = this.api.profile.isLoading;

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly saveError = signal<string | null>(null);

  private readonly model = signal<BusinessFormModel>({
    name: '',
    category: '',
    address: '',
    contactEmail: '',
    contactPhone: '',
  });

  protected readonly f = form(this.model, (p) => {
    required(p.name, { message: 'Business name is required' });
    email(p.contactEmail, { message: 'Enter a valid email address' });
  });

  constructor() {
    // Seed the form once the profile loads (or stays null for a fresh business).
    effect(() => {
      const profile = this.api.profile.value();
      if (profile) {
        this.model.set({
          name: profile.name,
          category: profile.category ?? '',
          address: profile.address ?? '',
          contactEmail: profile.contactEmail ?? '',
          contactPhone: profile.contactPhone ?? '',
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
    const request: UpdateBusinessProfileRequest = {
      name: m.name.trim(),
      category: m.category.trim() || null,
      address: m.address.trim() || null,
      contactEmail: m.contactEmail.trim() || null,
      contactPhone: m.contactPhone.trim() || null,
    };

    this.saving.set(true);
    this.saved.set(false);
    this.saveError.set(null);
    try {
      await firstValueFrom(this.api.updateProfile(request));
      this.api.profile.reload();
      this.saved.set(true);
    } catch {
      this.saveError.set('Could not save the business profile. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }
}
