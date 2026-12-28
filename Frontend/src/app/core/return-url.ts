import { links } from '@constants/links';

/**
 * The address of this page for the way back after signing in. Stripe adds a secret when it leads back from a payment, and
 * whoever has it can look at that payment. So it goes no further.
 */
export function returnUrlOf(url: string): string {
  const [path, query] = url.split('?', 2);
  if (!query) return url;
  const kept = query.split('&').filter((one) => !one.startsWith('payment_intent_client_secret='));
  return kept.length > 0 ? `${path}?${kept.join('&')}` : path;
}

/**
 * The page to go to after signing in. Only a path of this application counts, never another site. The result is checked and
 * not only the input: the browser shortens "/.//evil.example" to "//evil.example", and that is the address of another site.
 */
export function safeReturnUrl(value: string | null | undefined): string {
  if (!value?.startsWith('/')) return links.shop;
  try {
    const url = new URL(value, location.origin);
    const path = url.pathname + url.search + url.hash;
    const staysHere = url.origin === location.origin && !/^\/[/\\]/.test(path);
    return staysHere ? path : links.shop;
  } catch {
    return links.shop;
  }
}
