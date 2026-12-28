import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AppApi } from '../api/app-api';
import { AppInfo } from './app-info';
import { AppError } from './http/app-error';

describe('AppInfo', () => {
  const details = vi.fn();
  let info: AppInfo;

  beforeEach(() => {
    details.mockReset().mockReturnValue(of({ name: 'North', logo: null }));
    TestBed.configureTestingModule({ providers: [{ provide: AppApi, useValue: { details } }] });
    info = TestBed.inject(AppInfo);
  });

  it('asks the server only once, and again after a failure', async () => {
    details.mockReturnValueOnce(throwError(() => new AppError('offline')));
    await expect(info.load()).rejects.toThrow();
    expect(info.name()).toBe('LetsShop');
    await info.load();
    await info.load();
    expect(info.name()).toBe('North');
    expect(details).toHaveBeenCalledTimes(2);
  });

  it('takes over another name and logo', async () => {
    await info.load();
    expect(info.logo()).toBe('favicon.svg');
    details.mockReturnValue(of({ name: 'South', logo: '/api/logo' }));
    await info.refresh();
    expect([info.name(), info.logo()]).toEqual(['South', '/api/logo']);
  });
});
