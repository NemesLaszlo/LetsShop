import { administrator } from '../support/app';
import { testPages } from '../support/pages';

const scenario = administrator;

testPages([
  { name: 'administration-audit', path: '/admin/audit', heading: 'Audit', scenario },
  {
    name: 'administration-api-errors',
    path: '/admin/api-errors',
    heading: 'API errors',
    scenario,
  },
  { name: 'administration-log-files', path: '/admin/log-files', heading: 'Log files', scenario },
  { name: 'administration-status', path: '/admin/status', heading: 'Status', scenario },
  { name: 'administration-settings', path: '/admin/settings', heading: 'Settings', scenario },
]);
