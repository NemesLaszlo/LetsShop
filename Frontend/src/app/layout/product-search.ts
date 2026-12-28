import { Component, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIcon } from '@angular/material/icon';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { links } from '@constants/links';

const shortest = 2;
const longest = 50;

/** The search for products in the bar. Enter leads to the shop with `?search=`, from whatever page. */
@Component({
  selector: 'app-product-search',
  imports: [MatIcon],
  template: `
    <form role="search" aria-label="Products" (submit)="search($event)">
      <button type="submit" aria-label="Search"><mat-icon svgIcon="search" /></button>
      <input
        #field
        type="search"
        placeholder="Search products"
        aria-label="Search products"
        autocomplete="off"
        enterkeyhint="search"
        [attr.maxlength]="longest"
        [attr.aria-invalid]="tooShort() || null"
        [attr.aria-describedby]="tooShort() ? 'search-problem' : null"
        [value]="text()"
        (input)="type(field.value)"
      />
      @if (text()) {
        <button type="button" aria-label="Clear the search" (click)="clear(); field.focus()">
          <mat-icon svgIcon="close" />
        </button>
      }
    </form>
    <p id="search-problem" class="small" role="status">
      @if (tooShort()) {
        Type at least {{ shortest }} characters.
      }
    </p>
  `,
  styleUrl: './product-search.scss',
})
export class ProductSearch {
  private readonly router = inject(Router);
  protected readonly shortest = shortest;
  protected readonly longest = longest;

  private readonly searched = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map((query) => query.get('search') ?? '')),
    { requireSync: true },
  );
  /** What is in the field: what the address says, until somebody types. */
  protected readonly text = linkedSignal(() => this.searched());
  protected readonly tooShort = signal(false);

  protected type(text: string): void {
    this.text.set(text);
    this.tooShort.set(false);
  }

  protected search(event: Event): void {
    event.preventDefault();
    const search = this.text().trim();
    this.tooShort.set(search.length > 0 && search.length < shortest);
    if (!this.tooShort()) this.open(search);
  }

  protected clear(): void {
    this.type('');
    if (this.searched()) this.open('');
  }

  /** A new search looks through all products, so it starts without the filters and the page of the one before. */
  private open(search: string): void {
    void this.router.navigate([links.shop], { queryParams: { search: search || null } });
  }
}
