import { HttpErrorResponse } from '@angular/common/http';
import { AppError, ErrorKind, toAppError } from './app-error';
import { errorText, errorTexts } from './error-texts';

const response = (status: number, error: unknown = null) =>
  toAppError(new HttpErrorResponse({ status, error }));

describe('toAppError', () => {
  it.each<[number, ErrorKind]>([
    [0, 'offline'],
    [400, 'invalid'],
    [401, 'unauthorized'],
    [403, 'forbidden'],
    [404, 'notFound'],
    [409, 'conflict'],
    [413, 'invalid'],
    [418, 'unexpected'],
    [422, 'invalid'],
    [429, 'tooMany'],
    [500, 'server'],
    [503, 'offline'],
  ])('reads the status %i as "%s"', (status, kind) => {
    const error = response(status);
    expect(error.kind).toBe(kind);
    expect(error.message).not.toBe('');
  });

  it('chooses the text by the code and keeps the details', () => {
    const error = response(409, {
      requestId: 'abc',
      error: 'NotEnoughStock',
      message: 'The stock is too low.',
      details: { available: 2 },
    });
    expect(error).toMatchObject({ code: 'NotEnoughStock', details: { available: 2 } });
    expect(error.text).toBe('Only 2 in stock.');
  });

  it('takes the text of the server for a code that it does not know', () => {
    const error = response(400, { error: 'SomethingNew', message: 'Not on Sundays.' });
    expect(error.code).toBeNull();
    expect(error.text).toBe('Not on Sundays.');
  });

  it('tells a service that is away from a server that is away', () => {
    const error = response(503, { requestId: 'abc', error: 'PaymentUnavailable' });
    expect(error.kind).toBe('unavailable');
    expect(error.text).toContain('The payment service does not answer.');
    expect(error.text).toContain('Request: abc');
  });

  it('reads the texts for single fields', () => {
    const error = response(400, {
      error: 'InvalidInput',
      details: { UserName: ['Taken.', 'Too short.'], email: 'Not valid.', other: 5 },
    });
    expect(error.fields).toEqual({ userName: 'Taken.', email: 'Not valid.' });
  });

  it('does not show the text of an error inside the server', () => {
    const error = response(500, { requestId: 'abc', message: 'NullReferenceException at line 5' });
    expect(error.message).not.toContain('NullReference');
    expect(error.requestId).toBe('abc');
  });

  it.each([['a page of a proxy'], [null], [[1, 2]], [{ message: 5, details: 'text' }]])(
    'survives the body %j',
    (body) => expect(response(400, body).fields).toEqual({}),
  );

  it('keeps an AppError, also inside another error', () => {
    const error = new AppError('conflict');
    expect(toAppError(error)).toBe(error);
    expect(toAppError(new Error('wrapped', { cause: error }))).toBe(error);
    expect(toAppError('text').kind).toBe('unexpected');
  });
});

describe('errorText', () => {
  it('has a text for every code, with and without details', () => {
    for (const code of Object.keys(errorTexts)) {
      expect(errorText(code, {}), code).toMatch(/^[A-Z].*\.$/);
    }
    expect(errorText('NotEnoughStock', { available: 0 })).toBe('This product is sold out.');
  });

  it.each([null, '', 'constructor', 'SomethingNew'])('has none for %j', (code) => {
    expect(errorText(code, {})).toBeUndefined();
  });
});
