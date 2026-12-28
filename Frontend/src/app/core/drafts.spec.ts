import { forgetDrafts, keepDraft, readDraft } from './drafts';

describe('drafts', () => {
  beforeEach(() => sessionStorage.clear());

  it('belong to one user', () => {
    keepDraft('checkout', 'u1', { email: 'anna@example.com' });
    expect(readDraft('checkout', 'u1')).toEqual({ email: 'anna@example.com' });
    expect(readDraft('checkout', 'u2')).toBeUndefined();
  });

  it('are forgotten without touching anything else', () => {
    sessionStorage.setItem('other', '1');
    keepDraft('checkout', 'u1', {});
    forgetDrafts();
    expect(Object.keys(sessionStorage)).toEqual(['other']);
  });

  it('do not break on something unreadable', () => {
    sessionStorage.setItem('letsshop.draft.checkout', '{');
    expect(readDraft('checkout', 'u1')).toBeUndefined();
  });
});
