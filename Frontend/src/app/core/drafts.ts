const prefix = 'letsshop.draft.';

/**
 * What somebody has typed and not sent yet, such as the steps of the checkout. It survives a reload and a login that ran out,
 * ends with the tab, and belongs to one user. Signing out forgets all of it.
 */
export function readDraft<T>(name: string, userId: string): T | undefined {
  try {
    const kept = JSON.parse(sessionStorage.getItem(prefix + name) ?? 'null') as {
      userId: string;
      value: T;
    } | null;
    return kept?.userId === userId ? kept.value : undefined;
  } catch {
    return undefined;
  }
}

export function keepDraft(name: string, userId: string, value: unknown): void {
  try {
    sessionStorage.setItem(prefix + name, JSON.stringify({ userId, value }));
  } catch {
    // A browser that stores nothing forgets the draft with a reload.
  }
}

export function forgetDrafts(): void {
  try {
    Object.keys(sessionStorage)
      .filter((key) => key.startsWith(prefix))
      .forEach((key) => sessionStorage.removeItem(key));
  } catch {
    // Then nothing was kept either.
  }
}
