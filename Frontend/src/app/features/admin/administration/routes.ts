import { Routes } from '@angular/router';
import { needs } from '../../../core/guards';
import { StubPage } from '../../../shared/states/stub-page';

export default [
  { path: 'audit', title: 'Audit', canActivate: [needs('AuditReader')], component: StubPage },
  {
    path: 'api-errors',
    title: 'API errors',
    canActivate: [needs('ErrorAuditReader')],
    component: StubPage,
  },
  {
    path: 'log-files',
    title: 'Log files',
    canActivate: [needs('LogFilesReader')],
    component: StubPage,
  },
  { path: 'status', title: 'Status', canActivate: [needs('StatusReader')], component: StubPage },
  { path: 'settings', title: 'Settings', canActivate: [needs('SuperAdmin')], component: StubPage },
] satisfies Routes;
