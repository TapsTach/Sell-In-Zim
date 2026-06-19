import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';

@Component({
  selector: 'app-access-denied',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink],
  template: `
    <div class="card denied-card">
      <i class="ti ti-lock denied-icon"></i>
      <h1 class="card-title">Access denied</h1>
      <p class="card-subtitle">Your role does not have permission to view this page.</p>
      <a class="btn btn-primary" [routerLink]="homePath">Go to your home page</a>
    </div>
  `,
  styles: `
    .denied-card {
      max-width: 380px;
      margin: 60px auto;
      text-align: center;
    }

    .denied-icon {
      font-size: 28px;
      color: var(--color-text-danger);
    }
  `,
})
export class AccessDenied {
  protected readonly homePath = inject(AuthStore).landingPath();
}
