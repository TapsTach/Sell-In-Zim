import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from '../../core/auth/auth-api';

const CONFIRMATION =
  'If an account exists for that email address, a password reset link has been sent.';

@Component({
  selector: 'app-forgot-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField, RouterLink],
  template: `
    <div class="auth-page">
      <form class="auth-card" (submit)="send($event)">
        <div class="auth-logo"><i class="ti ti-key"></i></div>
        <h1 class="auth-title">Forgot password</h1>
        <p class="auth-subtitle">We will email you a reset link</p>

        @if (sent()) {
          <p class="banner banner-success" role="status">{{ confirmation }}</p>
        } @else {
          <div class="field">
            <label class="field-label" for="email">Email</label>
            <input id="email" type="email" placeholder="you@example.com" [formField]="f.email" />
            @if (f.email().touched() && f.email().errors().length) {
              <p class="field-error">{{ f.email().errors()[0].message }}</p>
            }
          </div>

          <button type="submit" class="btn btn-primary btn-block" [disabled]="loading()">
            {{ loading() ? 'Sending…' : 'Send reset link' }}
          </button>
        }

        <a class="auth-link" routerLink="/sign-in">Back to sign in</a>
      </form>
    </div>
  `,
})
export class ForgotPassword {
  private readonly api = inject(AuthApi);

  private readonly model = signal({ email: '' });

  protected readonly f = form(this.model, (p) => {
    required(p.email, { message: 'Email is required' });
    email(p.email, { message: 'Enter a valid email address' });
  });

  protected readonly loading = signal(false);
  protected readonly sent = signal(false);
  protected readonly confirmation = CONFIRMATION;

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    this.f().markAsTouched();
    if (this.f().invalid()) {
      return;
    }

    this.loading.set(true);
    try {
      await firstValueFrom(this.api.forgotPassword(this.model().email));
    } catch {
      // Always show the same confirmation — never reveal whether the address exists.
    } finally {
      this.loading.set(false);
      this.sent.set(true);
    }
  }
}
