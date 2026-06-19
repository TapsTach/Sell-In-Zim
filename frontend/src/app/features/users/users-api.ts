import { httpResource } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Role } from '../../core/auth/auth-api';

export interface UserAccount {
  id: number;
  email: string;
  username: string;
  role: Role;
  status: 'Pending' | 'Active' | 'Deactivated';
  createdAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class UsersApi {
  /**
   * The /api/users endpoint may not exist on the backend yet. The resource fetches it when
   * available; the list component renders a graceful empty/placeholder state otherwise so the
   * route always resolves and the app still builds.
   */
  readonly users = httpResource<UserAccount[]>(() => '/api/users', { defaultValue: [] });
}
