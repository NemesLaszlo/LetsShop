import { Routes } from '@angular/router';
import { needs } from '../../../core/guards';
import { StubPage } from '../../../shared/states/stub-page';

export default [
  // To disable or delete an account needs UserAdmin, and to give permissions SuperAdmin.
  { path: 'users', title: 'Users', canActivate: [needs('UserReader')], component: StubPage },
] satisfies Routes;
