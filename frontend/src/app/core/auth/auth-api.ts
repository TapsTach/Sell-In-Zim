import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export type Role = 'Owner' | 'Administrator' | 'Manager' | 'Cashier' | 'StockClerk';

/** Mirrors SignIn.Response / RefreshSession.Response on the backend. */
export interface SessionResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  userId: number;
  email: string;
  username: string;
  role: Role;
}

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);

  signIn(email: string, password: string) {
    return this.http.post<SessionResponse>('/api/auth/sign-in', { email, password });
  }

  refresh(refreshToken: string) {
    return this.http.post<SessionResponse>('/api/auth/refresh', { refreshToken });
  }

  signOut(refreshToken: string) {
    return this.http.post<void>('/api/auth/sign-out', { refreshToken });
  }

  forgotPassword(email: string) {
    return this.http.post<{ message: string }>('/api/auth/forgot-password', { email });
  }

  resetPassword(token: string, newPassword: string) {
    return this.http.post<void>('/api/auth/reset-password', { token, newPassword });
  }

  activate(token: string, password: string) {
    return this.http.post<void>('/api/auth/activate', { token, password });
  }

  changePassword(currentPassword: string, newPassword: string) {
    return this.http.post<void>('/api/auth/change-password', { currentPassword, newPassword });
  }
}
