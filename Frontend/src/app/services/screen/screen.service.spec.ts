import { BreakpointObserver } from '@angular/cdk/layout';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ScreenService, ScreenSize } from './screen.service';

describe('ScreenService', () => {
  it.each<[number, ScreenSize, boolean]>([
    [360, 'phone', false],
    [719, 'phone', false],
    [768, 'tablet', false],
    [1024, 'turned', true],
    [1440, 'desktop', true],
  ])('is at %i pixels a %s', (width, size, isWide) => {
    const observe = (queries: string[]) =>
      of({
        matches: true,
        breakpoints: Object.fromEntries(
          queries.map((query) => [query, width >= Number(/\d+/.exec(query)?.[0])]),
        ),
      });
    TestBed.configureTestingModule({
      providers: [{ provide: BreakpointObserver, useValue: { observe } }],
    });
    const screen = TestBed.inject(ScreenService);
    expect(screen.size()).toBe(size);
    expect(screen.isPhone()).toBe(size === 'phone');
    expect(screen.isWide()).toBe(isWide);
  });
});
