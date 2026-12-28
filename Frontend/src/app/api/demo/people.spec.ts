import { allPermissions, withIncluded } from './people';

describe('withIncluded', () => {
  it('adds what a permission includes, and nothing else', () => {
    expect(withIncluded(['OrderAdmin'])).toEqual(['OrderAdmin', 'OrderReader']);
    expect(withIncluded(['OrderReader'])).toEqual(['OrderReader']);
    expect(withIncluded([])).toEqual([]);
  });

  it('gives everything to SuperAdmin', () => {
    expect(withIncluded(['SuperAdmin']).sort()).toEqual(
      allPermissions.map(({ name }) => name).sort(),
    );
  });
});
