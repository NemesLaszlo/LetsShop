import { Page } from '../page';

/** Which page of a list. */
interface Wanted {
  page: number;
  pageSize: number;
}

/** The server counts the items to skip, the pages count from page 1. */
export function part({ page, pageSize }: Wanted): { Offset: number; Count: number } {
  return { Offset: (page - 1) * pageSize, Count: pageSize };
}

export function toPage<TDto, T>(
  answer: { items: TDto[]; totalItemCount: number },
  { page, pageSize }: Wanted,
  convert: (dto: TDto) => T,
): Page<T> {
  return { items: answer.items.map(convert), page, pageSize, total: answer.totalItemCount };
}

export function dateOrNull(time: string | null | undefined): Date | null {
  return time ? new Date(time) : null;
}
