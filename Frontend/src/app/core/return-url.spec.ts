import { links } from '@constants/links';
import { safeReturnUrl } from './return-url';

describe('safeReturnUrl', () => {
  it('keeps a path of the application', () => {
    expect(safeReturnUrl('/orders/7?tab=1#end')).toBe('/orders/7?tab=1#end');
    expect(safeReturnUrl('/basket?next=//example.com')).toBe('/basket?next=//example.com');
  });

  it.each([
    [undefined],
    [''],
    ['https://example.com/'],
    ['//example.com'],
    ['/\\example.com'],
    ['javascript:alert(1)'],
    ['basket'],
    // The browser shortens these to an address that starts with two slashes.
    ['/.//evil.example'],
    ['/x/..//evil.example'],
    ['/%2e//evil.example'],
    ['/./\\evil.example'],
  ])('replaces %j', (value) => expect(safeReturnUrl(value)).toBe(links.shop));
});
