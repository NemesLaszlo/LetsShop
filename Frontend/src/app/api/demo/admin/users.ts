import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { answerData, pageOf } from '@services/api/demo/data/scenario';
import { Page } from '@services/api/page';
import { PermissionInfo, UserAccount, UserQuery, UsersApi } from '../../admin/users-api';
import { allPermissions, changePerson, people } from '../people';

@Injectable()
export class DemoUsersApi extends UsersApi {
  search({ search, page }: UserQuery): Observable<Page<UserAccount>> {
    return answerData(() => {
      const text = search.trim().toLowerCase();
      const found = people.value.filter(({ userName, displayName }) =>
        `${userName} ${displayName}`.toLowerCase().includes(text),
      );
      return pageOf(found, page, 10);
    });
  }

  permissions(): Observable<PermissionInfo[]> {
    return answerData(() => allPermissions);
  }

  setPermissions(userId: string, permissions: string[]): Observable<void> {
    return answerData(() => changePerson(userId, { permissions }));
  }

  setDisabled(userId: string, disabled: boolean): Observable<void> {
    return answerData(() => changePerson(userId, { disabled }));
  }

  resetLink(userId: string): Observable<string> {
    return answerData(() => `${location.origin}/reset-password?token=demo-${userId}`);
  }

  delete(userId: string): Observable<void> {
    return answerData(() => {
      people.value = people.value.filter(({ id }) => id !== userId);
    });
  }
}
