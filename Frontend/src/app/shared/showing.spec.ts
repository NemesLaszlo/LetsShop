import { showing } from './showing';

describe('showing', () => {
  it.each([
    [1, 12, 18, 'Showing 1 to 12 of 18'],
    [2, 12, 18, 'Showing 13 to 18 of 18'],
    [2, 12, 24, 'Showing 13 to 24 of 24'],
    [1, 12, 12, '12 results'],
    [1, 12, 1, '1 result'],
    [1, 12, 0, '0 results'],
    [3, 12, 18, '18 results'],
  ])('describes page %i with %i of %i', (page, pageSize, total, expected) => {
    expect(showing({ page, pageSize, total })).toBe(expected);
  });
});
