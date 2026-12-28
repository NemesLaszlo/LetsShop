import { decimalText, formatMoney, parseMoney } from '@helpers/money';

const usd = { code: 'usd', digits: 2 };
const jpy = { code: 'jpy', digits: 0 };
const kwd = { code: 'kwd', digits: 3 };

describe('formatMoney', () => {
  it.each([
    [0, usd, '$0.00'],
    [5, usd, '$0.05'],
    [1099, usd, '$10.99'],
    [99_999_999, usd, '$999,999.99'],
    [-250, usd, '-$2.50'],
    [1099, jpy, '¥1,099'],
    [0, jpy, '¥0'],
    [1099, kwd, 'KWD 1.099'],
    [7, kwd, 'KWD 0.007'],
  ])('writes %i of %o', (amount, currency, expected) => {
    expect(formatMoney(amount, currency).replace('\u00a0', ' ')).toBe(expected);
  });

  it('follows the digits of the server and not those of the browser', () => {
    // Browsers would write the Icelandic crown without digits.
    expect(formatMoney(1050, { code: 'isk', digits: 2 }).replace('\u00a0', ' ')).toBe('ISK 10.50');
  });
});

describe('parseMoney', () => {
  it.each([
    ['10.99', 2, 1099],
    ['10', 2, 1000],
    ['10.', 2, 1000],
    ['10.5', 2, 1050],
    ['.5', 2, 50],
    [' 1,234.50 ', 2, 123450],
    ['1,234,567', 0, 1234567],
    // With floating point, 1.15 * 100 is 114.99999999999999.
    ['1.15', 2, 115],
    ['4.35', 2, 435],
    ['1.005', 3, 1005],
    ['1099', 0, 1099],
  ])('reads %j with %i digits', (text, digits, expected) => {
    expect(parseMoney(text, digits)).toBe(expected);
  });

  it.each([
    ['', 2],
    ['.', 2],
    ['12,50', 2],
    ['1,23', 2],
    ['12.345', 2],
    ['12.5', 0],
    ['-5', 2],
    ['1e3', 2],
    ['$5', 2],
    ['five', 2],
    ['99999999999999999999', 2],
  ])('refuses %j with %i digits', (text, digits) => {
    expect(parseMoney(text, digits)).toBeNull();
  });

  it.each([0, 2, 3])('gives back what decimalText wrote, with %i digits', (digits) => {
    for (const amount of [0, 1, 9, 10, 99, 100, 1005, 99_999_999]) {
      expect(parseMoney(decimalText(amount, digits), digits)).toBe(amount);
    }
  });
});
