import { administrator } from '../support/app';
import { testPages } from '../support/pages';

testPages([
  { name: 'admin-overview', path: '/admin', heading: 'Overview', scenario: administrator },
]);
