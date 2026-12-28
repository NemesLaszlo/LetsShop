import { Routes } from '@angular/router';
import { adminStartGuard } from '../../../layout/admin-menu';
import { StubPage } from '../../../shared/states/stub-page';

export default [
  {
    path: '',
    pathMatch: 'full',
    title: 'Overview',
    // Needs OrderReader, as its entry in the menu says. Others are led to their first page.
    canActivate: [adminStartGuard],
    component: StubPage,
  },
] satisfies Routes;
