import { Component, input } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { TabBar, tabOrFirst } from './tab-bar';

const tabs = [
  { id: 'items', label: 'Items' },
  { id: 'history', label: 'History' },
];

@Component({
  imports: [TabBar],
  template: '<app-tab-bar label="Order" [tabs]="tabs" [selected]="tab()">Content</app-tab-bar>',
})
class Page {
  readonly tab = input<string>();
  protected readonly tabs = tabs;
}

describe('TabBar', () => {
  it('keeps the chosen tab in the address', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: '**', component: Page }], withComponentInputBinding())],
    });
    const harness = await RouterTestingHarness.create('/?page=3&other=1');
    const element = harness.routeNativeElement as HTMLElement;
    const buttons = [...element.querySelectorAll<HTMLElement>('[role="tab"]')];
    const selected = () =>
      element.querySelector('[role="tab"][aria-selected="true"]')?.textContent?.trim();
    expect(selected()).toBe('Items');

    buttons[1].click();
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/?other=1&tab=history');
    expect(selected()).toBe('History');

    buttons[0].click();
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/?other=1');
  });

  it('takes the first tab for an unknown name', () => {
    expect(tabOrFirst(tabs, 'history')).toBe('history');
    expect(tabOrFirst(tabs, 'nothing')).toBe('items');
    expect(tabOrFirst(tabs, undefined)).toBe('items');
  });
});
