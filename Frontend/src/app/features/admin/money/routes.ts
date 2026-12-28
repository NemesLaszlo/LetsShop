import { Routes } from '@angular/router';
import { needs } from '../../../core/guards';
import { StubPage } from '../../../shared/states/stub-page';

const canActivate = [needs('OrderAdmin')];

export default [
  { path: 'refunds', title: 'Refunds', canActivate, component: StubPage },
  { path: 'disputes', title: 'Disputes', canActivate, component: StubPage },
] satisfies Routes;
