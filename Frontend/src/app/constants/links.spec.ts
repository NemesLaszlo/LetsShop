import { Routes } from '@angular/router';
import { routes } from '../app.routes';
import { links } from './links';

/** Every address of the routes, with those that are loaded later. */
async function addresses(list: Routes, before = ''): Promise<string[]> {
  const found = await Promise.all(
    list.map(async (route) => {
      const path = [before, route.path].filter(Boolean).join('/');
      const loaded = route.loadChildren
        ? ((await route.loadChildren()) as Routes | { default: Routes })
        : [];
      const children = [
        ...(route.children ?? []),
        ...('default' in loaded ? loaded.default : loaded),
      ];
      return children.length > 0 ? addresses(children, path) : [`/${path}`];
    }),
  );
  return found.flat();
}

describe('links', () => {
  it('lead to pages that exist', async () => {
    const known = await addresses(routes);
    const wanted = Object.values(links)
      .map((link) => (typeof link === 'string' ? link : link(':id')))
      .map((link) => link.replace('/checkout/payment/:id', '/checkout/payment/:orderId'))
      .map((link) => link.replace('/checkout/:id', '/checkout/:step'));
    expect(wanted.filter((link) => !known.includes(link))).toEqual([]);
  });
});
