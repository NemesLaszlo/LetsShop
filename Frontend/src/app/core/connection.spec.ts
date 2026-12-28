import { TestBed } from '@angular/core/testing';
import { Connection } from './connection';

describe('Connection', () => {
  it('follows the network of the browser', () => {
    const onLine = vi.spyOn(window.navigator, 'onLine', 'get').mockReturnValue(true);
    const { online } = TestBed.inject(Connection);
    expect(online()).toBe(true);

    onLine.mockReturnValue(false);
    window.dispatchEvent(new Event('offline'));
    expect(online()).toBe(false);

    onLine.mockReturnValue(true);
    window.dispatchEvent(new Event('online'));
    expect(online()).toBe(true);
    onLine.mockRestore();
  });
});
