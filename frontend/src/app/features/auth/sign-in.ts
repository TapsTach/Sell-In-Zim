import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormField, email, form, required } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';

@Component({
  selector: 'app-sign-in',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormField, RouterLink, NgOptimizedImage],
  template: `
    <div class="auth-page">
      <form class="auth-card" (submit)="signIn($event)">
        <div class="auth-logo"><img ngSrc="icon.png" width="40" height="40" alt="" /></div>
        <h1 class="auth-title">Sale In Zim</h1>
        <p class="auth-subtitle">Sign in to continue</p>

        @if (failed()) {
          <p class="banner banner-danger" role="alert">
            Sign-in failed. Check your email and password and try again.
          </p>
        }

        <div class="field">
          <label class="field-label" for="email">Email</label>
          <input id="email" type="email" placeholder="you@example.com" [formField]="f.email" />
          @if (f.email().touched() && f.email().errors().length) {
            <p class="field-error">{{ f.email().errors()[0].message }}</p>
          }
        </div>

        <div class="field">
          <label class="field-label" for="password">Password</label>
          <input id="password" type="password" [formField]="f.password" />
          @if (f.password().touched() && f.password().errors().length) {
            <p class="field-error">{{ f.password().errors()[0].message }}</p>
          }
        </div>

        <button type="submit" class="btn btn-primary btn-block" [disabled]="loading()">
          {{ loading() ? 'Signing in…' : 'Sign in' }}
        </button>

        <a class="auth-link" routerLink="/forgot-password">Forgot password?</a>
      </form>
    </div>
  `,
})
export class SignIn {
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly model = signal({ email: '', password: '' });

  protected readonly f = form(this.model, (p) => {
    required(p.email, { message: 'Email is required' });
    email(p.email, { message: 'Enter a valid email address' });
    required(p.password, { message: 'Password is required' });
  });

  protected readonly loading = signal(false);
  protected readonly failed = signal(false);

  protected async signIn(event: Event): Promise<void> {
    event.preventDefault();
    this.f().markAsTouched();
    if (this.f().invalid()) {
      return;
    }

    this.loading.set(true);
    this.failed.set(false);
    try {
      const { email, password } = this.model();
      await this.store.signIn(email, password);
      const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
      await this.router.navigateByUrl(returnUrl ?? this.store.landingPath());
    } catch {
      // Generic message — never reveals whether the email exists.
      this.failed.set(true);
    } finally {
      this.loading.set(false);
    }
  }
}
