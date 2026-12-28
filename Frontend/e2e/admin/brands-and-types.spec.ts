import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-brands', path: '/admin/brands', heading: 'Brands', scenario: administrator },
  { name: 'admin-types', path: '/admin/types', heading: 'Types', scenario: administrator },
]);
