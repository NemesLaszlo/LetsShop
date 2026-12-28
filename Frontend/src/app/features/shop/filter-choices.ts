import { CatalogName } from '../../api/catalog-api';
import { Choice } from '../../shared/form/select-field';
import { CatalogNames } from './shop-query';

const withAll = (label: string, names: readonly CatalogName[]): readonly Choice<string>[] => [
  { value: '', label },
  ...names.map(({ id, name }) => ({ value: id, label: name })),
];

/** What the filters offer. Until the names are there, that is only the choice that hides nothing. */
export function filterChoices(names: CatalogNames | undefined) {
  return {
    brands: withAll('All brands', names?.brands ?? []),
    types: withAll('All types', names?.types ?? []),
  };
}
export type FilterChoices = ReturnType<typeof filterChoices>;
