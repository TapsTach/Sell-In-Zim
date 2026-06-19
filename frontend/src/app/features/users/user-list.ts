import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UserAccount, UsersApi } from './users-api';

@Component({
  selector: 'app-user-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [],
  templateUrl: './user-list.html',
})
export class UserList {
  private readonly api = inject(UsersApi);

  protected readonly users = this.api.users.value;
  protected readonly loading = this.api.users.isLoading;
  protected readonly error = this.api.users.error;

  protected pillClass(status: UserAccount['status']): string {
    switch (status) {
      case 'Active':
        return 'pill pill-success';
      case 'Pending':
        return 'pill pill-info';
      default:
        return 'pill pill-muted';
    }
  }
}
