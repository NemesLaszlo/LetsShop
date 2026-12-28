import AxeBuilder from '@axe-core/playwright';
import { expect, Locator, Page } from '@playwright/test';

// What every page has to pass. `checks.spec.ts` proves that each of them notices a page that is broken.

/** A slow computer may still be at the layout of the last change, so each check looks again for a while. */
const patience = { timeout: 3000 };

export async function expectNoSidewaysScroll(page: Page): Promise<void> {
  const tooWide = () =>
    page.evaluate(
      () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
    );
  await expect.poll(tooWide, patience).toBe(0);
}

/** A text that does not fit ends with "…". Anything else that is wider than its frame is cut off by mistake. */
export async function expectNothingCutOff(page: Page): Promise<void> {
  const cutOff = () =>
    page.evaluate(() =>
      [...document.querySelectorAll<HTMLElement>('app-root *, .cdk-overlay-container *')]
        .filter((element) => {
          const { overflowX, textOverflow } = getComputedStyle(element);
          return (
            ['hidden', 'clip'].includes(overflowX) &&
            textOverflow !== 'ellipsis' &&
            element.scrollWidth > element.clientWidth + 1 &&
            !element.closest(
              '.visually-hidden, .cdk-visually-hidden, .mat-ripple, mat-progress-spinner',
            )
          );
        })
        .map((element) => `${element.tagName}.${element.className}`),
    );
  await expect.poll(cutOff, patience).toEqual([]);
}

/**
 * The fonts of other systems have wider letters, and some people widen them themselves. With the distances that WCAG 1.4.12
 * names, nothing may be cut off, run out of its place or push the page wider than the window. The page stays like that.
 */
export async function expectRoomForWiderLetters(page: Page): Promise<void> {
  await page.evaluate(() => {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync('* { letter-spacing: 0.12em !important; word-spacing: 0.16em !important }');
    document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
  });
  await expectNoSidewaysScroll(page);
  await expectNothingCutOff(page);
  // The text itself, because the area for a finger may reach further than the button.
  const tooNarrow = () =>
    page.evaluate(() => {
      const runsOut = (element: HTMLElement) => {
        const { left, right } = element.getBoundingClientRect();
        const texts = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
        const range = document.createRange();
        while (texts.nextNode()) {
          range.selectNodeContents(texts.currentNode);
          const text = range.getBoundingClientRect();
          const parent = texts.currentNode.parentElement;
          // The mark at a corner stands over the edge on purpose.
          const isHidden = parent?.closest('app-badge, .visually-hidden, .cdk-visually-hidden');
          const isShortened = parent && getComputedStyle(parent).textOverflow === 'ellipsis';
          if (text.width === 0 || isHidden || isShortened) continue;
          if (text.left < left - 1 || text.right > right + 1) return true;
        }
        return false;
      };
      return [...document.querySelectorAll<HTMLElement>('a, button, li, label, [role="option"]')]
        .filter((element) => element.checkVisibility() && runsOut(element))
        .map((element) => `${element.tagName} "${element.textContent?.trim()}"`);
    });
  await expect.poll(tooNarrow, patience).toEqual([]);
}

export async function expectAccessible(page: Page, skippedRules: string[] = []): Promise<void> {
  const { violations } = await new AxeBuilder({ page })
    .disableRules(skippedRules)
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'])
    .analyze();
  const found = violations.map(
    ({ id, nodes }) => `${id}: ${nodes.map((one) => one.target).join(' | ')}`,
  );
  expect(found).toEqual([]);
}

/**
 * Measures everything that can be pressed through its middle: 44 x 44 pixels have to belong to it. That is not its box, but
 * what a finger really meets there. Links inside a sentence are as high as the line, which WCAG allows.
 */
export async function expectTouchTargets(page: Page): Promise<void> {
  const tooSmall = () =>
    page.evaluate(() => {
      const needed = 44;
      const pressable = 'a[href], button, input, textarea, [role="combobox"], [role="option"]';
      const meets = (element: Element, x: number, y: number) => {
        const hit = document.elementFromPoint(x, y);
        if (!hit) return false;
        // Something that lies above the page for a moment, such as a toast
        const [above, own] = [hit, element].map((one) => one.closest('.cdk-overlay-container'));
        if (above && !own) return true;
        const field = element.closest('mat-form-field, mat-checkbox, mat-radio-button');
        return element.contains(hit) || (field?.contains(hit) ?? false);
      };
      /** How many pixels belong to the element on the line through this point. */
      const wide = (element: Element, x: number, y: number, stepX: number, stepY: number) => {
        const reach = (sign: number) => {
          let steps = 0;
          while (
            steps < needed &&
            meets(element, x + sign * steps * stepX, y + sign * steps * stepY)
          ) {
            steps++;
          }
          return steps;
        };
        // The middle counts twice, which makes up for the half pixels at the edges.
        return reach(1) + reach(-1);
      };
      return [...document.querySelectorAll<HTMLElement>(pressable)]
        .filter((element) => {
          if (!element.checkVisibility() || element.closest('p, .visually-hidden, .skip'))
            return false;
          const box = element.getBoundingClientRect();
          const [x, y] = [box.x + box.width / 2, box.y + box.height / 2];
          // Outside of the window, or behind a dialog
          if (box.top < 0 || box.bottom > innerHeight || !meets(element, x, y)) return false;
          return wide(element, x, y, 1, 0) < needed || wide(element, x, y, 0, 1) < needed;
        })
        .map((element) => {
          const { width, height } = element.getBoundingClientRect();
          const name = element.getAttribute('aria-label') ?? element.textContent?.trim();
          return `${element.tagName} "${name}" ${Math.round(width)}x${Math.round(height)}`;
        });
    });
  await expect.poll(tooSmall, patience).toEqual([]);
}

/**
 * Opens an on-screen keyboard, as far as a test can: with the focus in the field, the window gets the height that a keyboard
 * leaves. The field and the button of its form can then be scrolled into view, and nothing lies over them.
 */
export async function expectReachableWithKeyboard(
  page: Page,
  field: Locator,
  button: Locator,
): Promise<void> {
  const before = page.viewportSize();
  await field.focus();
  await page.setViewportSize({ width: before?.width ?? 360, height: 380 });
  for (const target of [field, button]) {
    await target.scrollIntoViewIfNeeded();
    const problem = await target.evaluate((element) => {
      const box = element.getBoundingClientRect();
      if (box.top < 0 || box.bottom > innerHeight) return 'It does not fit into what is left.';
      const isFree = [box.top + 3, box.top + box.height / 2, box.bottom - 3].every((y) => {
        const hit = document.elementFromPoint(box.x + box.width / 2, y);
        const field = element.closest('mat-form-field');
        return !!hit && (element.contains(hit) || !!field?.contains(hit));
      });
      return isFree ? '' : 'Something lies over it.';
    });
    expect(problem, target.toString()).toBe('');
  }
  if (before) await page.setViewportSize(before);
}
