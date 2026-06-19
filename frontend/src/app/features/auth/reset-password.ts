import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormField, form, minLength, required } from '@angular/forms/signals';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from '../../core/auth/auth-api';
import { passwordStrength } from './password-strength';

@Component({
  selector: 'app-reset-password',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField, RouterLink],
  template: `
    <div class="auth-page">
      <form class="auth-card" (submit)="reset($event)">
        <div class="auth-logo"><i class="ti ti-lock"></i></div>
        <h1 class="auth-title">Reset password</h1>
        <p class="auth-subtitle">Choose a new password for your account</p>

        @if (done()) {
          <p class="banner banner-success" role="status">
            Your password has been reset. You can now sign in.
          </p>
          <a class="auth-link" routerLink="/sign-in">Go to sign in</a>
        } @else {
          @if (failed()) {
            <p class="banner banner-danger" role="alert">
              This reset link is invalid or has expired. Request a new one.
            </p>
          }

          <div class="field">
            <label class="field-label" for="password">New password</label>
            <input id="password" type="password" [formField]="f.password" />
            <div class="strength-meter">
              @for (segment of [1, 2, 3, 4]; track segment) {
                <div class="segment" [class]="segment <= strength().score ? 'segment ' + strength().tone : 'segment'"></div>
              }
            </div>
            <p class="strength-label">{{ strength().label }}</p>
            @if (f.password().touched() && f.password().errors().length) {
              <p class="field-error">{{ f.password().errors()[0].message }}</p>
            }
          </div>

          <div class="field">
            <label class="field-label" for="confirm">Confirm new password</label>
            <input id="confirm" type="password" [formField]="f.confirm" />
            @if (mismatch()) {
              <p class="field-error">Passwords do not match</p>
            }
          </div>

          <button type="submit" class="btn btn-primary btn-block" [disabled]="loading()">
            {{ loading() ? 'Resetting…' : 'Reset password' }}
          </button>
          <a class="auth-link" routerLink="/forgot-password">Request a new link</a>
        }
      </form>
    </div>
  `,
})
export class ResetPassword {
  private readonly api = inject(AuthApi);
  private readonly route = inject(ActivatedRoute);

  private readonly model = signal({ password: '', confirm: '' });

  protected readonly f = form(this.model, (p) => {
    required(p.password, { message: 'Password is required' });
    minLength(p.password, 8, { message: 'Password must be at least 8 characters' });
    required(p.confirm, { message: 'Confirm your password' });
  });

  protected readonly strength = computed(() => passwordStrength(this.model().password));
  protected readonly mismatch = computed(
    () =>
      this.f.confirm().touched() &&
      this.model().confirm.length > 0 &&
      this.model().password !== this.model().confirm,
  );

  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly done = signal(false);

  protected async reset(event: Event): Promise<void> {
    event.preventDefault();
    this.f().markAsTouched();
    if (this.f().invalid() || this.model().password !== this.model().confirm) {
      return;
    }

    const token = this.route.snapshot.queryParamMap.get('token');
    if (!token) {
      this.failed.set(true);
      return;
    }

    this.loading.set(true);
    this.failed.set(false);
    try {
      await firstValueFrom(this.api.resetPassword(token, this.model().password));
      this.done.set(true);
    } catch {
      this.failed.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
