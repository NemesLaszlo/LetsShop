import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-users', path: '/admin/users', heading: 'Users', scenario: administrator },
]);
