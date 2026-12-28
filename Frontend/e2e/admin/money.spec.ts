import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-refunds', path: '/admin/refunds', heading: 'Refunds', scenario: administrator },
  { name: 'admin-disputes', path: '/admin/disputes', heading: 'Disputes', scenario: administrator },
]);
