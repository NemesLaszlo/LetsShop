import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import { PostalAddress } from '../../api/addresses-api';
import { addressRules, emptyAddress, toAddressForm, toPostalAddress } from './address-form';
import { AddressText } from './address-text';

const address: PostalAddress = {
  firstName: 'Anna',
  lastName: 'Example',
  line1: '12 Harbor Street',
  line2: null,
  city: 'Portland',
  state: null,
  postalCode: '04101',
  country: 'US',
};

@Component({ template: '' })
class Page {
  readonly model = signal(toAddressForm(address));
  readonly form = form(
    this.model,
    addressRules(() => ['US', 'CA']),
  );
}

describe('the form of an address', () => {
  it('gives the address back, with null for what is left out', () => {
    expect(toPostalAddress(toAddressForm(address))).toEqual(address);
    expect(toPostalAddress({ ...toAddressForm(address), city: ' Portland ', line2: ' ' })).toEqual(
      address,
    );
  });

  it('asks for everything that a parcel needs', () => {
    const page = TestBed.createComponent(Page).componentInstance;
    expect(page.form().valid()).toBe(true);
    page.model.set(emptyAddress());
    const wrong = new Set(
      page
        .form()
        .errorSummary()
        .map(({ message }) => message),
    );
    expect([...wrong]).toEqual([
      'Enter the first name.',
      'Enter the last name.',
      'Enter the street and number.',
      'Enter the city.',
      'Enter the ZIP or postal code.',
      'Choose a country that the shop ships to.',
    ]);
  });

  it.each([
    [{ city: '   ' }, 'Enter the city.'],
    [{ postalCode: '1'.repeat(21) }, 'Use at most 20 characters.'],
    [{ country: 'HU' }, 'Choose a country that the shop ships to.'],
  ])('refuses %o', (change, message) => {
    const page = TestBed.createComponent(Page).componentInstance;
    page.model.update((value) => ({ ...value, ...change }));
    expect(page.form().errorSummary()[0]?.message).toBe(message);
  });
});

it.each([
  [{}, ['Anna Example', '12 Harbor Street', 'Portland, 04101', 'United States']],
  [
    { line2: 'Apartment 4', state: 'ME' },
    ['Anna Example', '12 Harbor Street', 'Apartment 4', 'Portland, ME 04101', 'United States'],
  ],
])('writes an address with %o', (change, lines) => {
  const fixture = TestBed.createComponent(AddressText);
  fixture.componentRef.setInput('address', { ...address, ...change });
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  expect([...element.querySelectorAll('span')].map((one) => one.textContent)).toEqual(lines);
});
