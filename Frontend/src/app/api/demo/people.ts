import { Kept, scenario } from '@services/api/demo/data/scenario';
import { Permission } from '../../core/permissions';
import { PermissionInfo, UserAccount } from '../admin/users-api';

/** What the server knows: which permissions each one includes directly. */
const tree: Record<Exclude<Permission, 'SuperAdmin'>, Permission[]> = {
  UserReader: [],
  UserAdmin: ['UserReader'],
  AuditReader: [],
  ErrorAuditReader: [],
  LogFilesReader: [],
  StatusReader: [],
  CatalogAdmin: [],
  OrderReader: [],
  OrderAdmin: ['OrderReader'],
};
const others = Object.keys(tree) as (keyof typeof tree)[];

/** Everything that somebody with these permissions may do. */
export function withIncluded(given: readonly string[]): string[] {
  if (given.includes('SuperAdmin')) return [...others, 'SuperAdmin'];
  const found = new Set(given);
  // A set goes on to what is added during the loop.
  for (const one of found) tree[one as keyof typeof tree]?.forEach((name) => found.add(name));
  return [...found];
}

export const allPermissions: PermissionInfo[] = [...others, 'SuperAdmin'].map((name) => ({
  name,
  includes: withIncluded([name]).filter((one) => one !== name),
}));

/** One person for each kind of work, and customers. */
const start: [displayName: string, ...permissions: Permission[]][] = [
  ['Anna'],
  ['Mark', 'SuperAdmin'],
  ['Vera', 'CatalogAdmin'],
  ['Jonas', 'OrderAdmin'],
  ['Priya', 'OrderReader'],
  ['Tomas', 'UserAdmin'],
  ['Ines', 'AuditReader'],
  ['Lucas', 'ErrorAuditReader', 'LogFilesReader', 'StatusReader'],
  ['Mei'],
  ['Oskar'],
  ['Noor'],
  ['Elif'],
];

export const people = new Kept<UserAccount[]>('people', () =>
  start.map(([displayName, ...permissions], index) => {
    const userName = displayName.toLowerCase();
    return {
      id: `u${index + 1}`,
      userName,
      displayName,
      email: `${userName}@example.com`,
      permissions,
      disabled: userName === 'oskar',
    };
  }),
);

/** The signed-in one. */
export function me(): UserAccount | undefined {
  const { user } = scenario();
  return people.value.find(({ userName }) => userName === user);
}

export function changePerson(id: string, change: Partial<UserAccount>): void {
  people.value = people.value.map((one) => (one.id === id ? { ...one, ...change } : one));
}
