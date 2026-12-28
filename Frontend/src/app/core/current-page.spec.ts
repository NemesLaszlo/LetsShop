import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { CurrentPage } from './current-page';

@Component({ template: '' })
class Page {}

describe('CurrentPage', () => {
  it('has the address and what the routes say, the inner one last', async () => {
    const parents = [{ label: 'Orders', link: '/admin/orders' }];
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: 'admin',
            data: { admin: true, noSearch: true },
            children: [{ path: 'orders/:id', component: Page, data: { parents, noSearch: false } }],
          },
          { path: '', component: Page },
        ]),
      ],
    });
    const page = TestBed.inject(CurrentPage);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/admin/orders/o1?tab=notes');
    expect(page.url()).toBe('/admin/orders/o1?tab=notes');
    expect(page.data()).toEqual({ admin: true, noSearch: false, parents });
    await harness.navigateByUrl('/');
    expect(page.data()).toEqual({});
  });
});
