import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthApi, Role, SessionResponse } from './auth-api';

const STORAGE_KEY = 'siz.session';

function readPersistedSession(): SessionResponse | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as SessionResponse) : null;
  } catch {
    return null;
  }
}

/**
 * Landing route per role. Owner/Administrator/Manager run the back office and land on the
 * dashboard; Cashier and StockClerk land on /products for now (the POS surface is not built
 * yet) so every role lands somewhere that exists.
 */
export function landingPathFor(role: Role): string {
  switch (role) {
    case 'Owner':
    case 'Administrator':
    case 'Manager':
      return '/dashboard';
    default:
      return '/products';
  }
}

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(AuthApi);

  private readonly sessionSignal = signal<SessionResponse | null>(readPersistedSession());
  private refreshInFlight: Promise<boolean> | null = null;

  readonly session = this.sessionSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.sessionSignal() !== null);
  readonly role = computed<Role | null>(() => this.sessionSignal()?.role ?? null);
  readonly accessToken = computed(() => this.sessionSignal()?.accessToken ?? null);
  readonly username = computed(() => this.sessionSignal()?.username ?? '');
  readonly email = computed(() => this.sessionSignal()?.email ?? '');

  landingPath(): string {
    const role = this.role();
    return role ? landingPathFor(role) : '/sign-in';
  }

  /** Throws on invalid credentials / lockout — callers show a generic failure message. */
  async signIn(email: string, password: string): Promise<void> {
    const session = await firstValueFrom(this.api.signIn(email, password));
    this.setSession(session);
  }

  /** Best-effort server sign-out, then always clears the local session. */
  async signOut(): Promise<void> {
    const refreshToken = this.sessionSignal()?.refreshToken;
    if (refreshToken) {
      try {
        await firstValueFrom(this.api.signOut(refreshToken));
      } catch {
        // The local session is cleared regardless of server availability.
      }
    }
    this.clearSession();
  }

  /**
   * Attempts one token refresh; concurrent callers share the same in-flight attempt.
   * Returns false (and clears the session) when the refresh token is rejected.
   */
  refreshSession(): Promise<boolean> {
    this.refreshInFlight ??= this.doRefresh().finally(() => (this.refreshInFlight = null));
    return this.refreshInFlight;
  }

  clearSession(): void {
    this.sessionSignal.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  private async doRefresh(): Promise<boolean> {
    const refreshToken = this.sessionSignal()?.refreshToken;
    if (!refreshToken) {
      return false;
    }
    try {
      const session = await firstValueFrom(this.api.refresh(refreshToken));
      this.setSession(session);
      return true;
    } catch {
      this.clearSession();
      return false;
    }
  }

  private setSession(session: SessionResponse): void {
    this.sessionSignal.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }
}
