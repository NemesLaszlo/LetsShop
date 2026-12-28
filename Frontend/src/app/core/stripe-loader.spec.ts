import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AppInfo } from './app-info';
import { StripeLoader } from './stripe-loader';

const scripts = () => [
  ...document.querySelectorAll<HTMLScriptElement>('script[src^="https://js.stripe.com"]'),
];

describe('StripeLoader', () => {
  const payments = signal<{ publishableKey: string | null }>({ publishableKey: 'pk_test_123' });
  let loader: StripeLoader;

  beforeEach(() => {
    payments.set({ publishableKey: 'pk_test_123' });
    TestBed.configureTestingModule({
      providers: [{ provide: AppInfo, useValue: { payments } }],
    });
    loader = TestBed.inject(StripeLoader);
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    scripts().forEach((script) => script.remove());
  });

  it('asks nobody while there is no key', async () => {
    payments.set({ publishableKey: null });
    await expect(loader.load()).rejects.toThrow('Payments are not set up yet.');
    expect(scripts()).toHaveLength(0);
  });

  it('explains a script that does not load, and tries again the next time', async () => {
    // The package tries a second time by itself before it gives up.
    const fail = async () => {
      const seen = new Set<HTMLScriptElement>();
      while (seen.size < 2) {
        await vi.waitUntil(() => scripts().some((one) => !seen.has(one)));
        const script = scripts().find((one) => !seen.has(one))!;
        seen.add(script);
        script.dispatchEvent(new Event('error'));
      }
    };
    const loaded = expect(loader.load()).rejects.toThrow('blocks js.stripe.com');
    await fail();
    await loaded;

    const stripe = { _registerWrapper: vi.fn() };
    const create = vi.fn(() => stripe);
    vi.stubGlobal('Stripe', create);
    expect(await loader.load()).toBe(stripe);
    expect(create).toHaveBeenCalledWith('pk_test_123', { locale: 'en' });
  });
});
