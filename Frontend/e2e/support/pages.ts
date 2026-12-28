import { expect, Page, test } from '@playwright/test';
import { join } from 'node:path';
import type { Scenario } from '../../src/app/services/api/demo/data/scenario';
import { collectErrors, customer, ready, settled, useScenario } from './app';
import {
  expectAccessible,
  expectNoSidewaysScroll,
  expectNothingCutOff,
  expectRoomForWiderLetters,
  expectTouchTargets,
} from './checks';

export interface TestedPage {
  /** Also the name of the picture, so it is different from all others: begin it with the feature. */
  name: string;
  path: string;
  heading: string;
  /** Without it, the customer "Anna" is signed in. */
  scenario?: Scenario;
  /** Before the page is opened, for example `standInForStripe`. */
  before?: (page: Page) => Promise<unknown>;
  /** Opens something on the page first, such as a menu or a dialog. */
  open?: (page: Page) => Promise<void>;
  /** The page fills the window and scrolls inside, or something lies above it, so the window keeps its size. */
  fixed?: boolean;
  /** Rules of axe that do not count here. Say why. */
  skippedRules?: string[];
}

/**
 * Checks every page in both themes: its heading, nothing wider than the screen or cut off, no error in the console,
 * accessible (axe), large enough for a finger on the sizes with touch, and with room for wider letters. `npm run screenshots`
 * takes the pictures of the same pages.
 */
export function testPages(pages: readonly TestedPage[]): void {
  for (const theme of ['light', 'dark'] as const) {
    test.describe(theme, () => {
      test.use({ colorScheme: theme });

      for (const tested of pages) {
        test(tested.name, async ({ page }) => {
          const errors = collectErrors(page);
          await show(page, tested);
          await expectNoSidewaysScroll(page);
          await expectNothingCutOff(page);
          await expectAccessible(page, tested.skippedRules);
          if (test.info().project.use.hasTouch) await expectTouchTargets(page);
          // The colors make no difference for the width.
          if (theme === 'light') await expectRoomForWiderLetters(page);
          expect(errors).toEqual([]);
        });

        test(`picture of ${tested.name}`, { tag: '@picture' }, async ({ page }) => {
          await show(page, tested);
          await picturesShown(page);
          const folder = process.env['SCREENSHOTS'] ?? 'test-results/screenshots';
          await page.screenshot({
            path: join(folder, `${tested.name}-${theme}-${test.info().project.name}.png`),
            animations: 'disabled',
          });
        });
      }
    });
  }
}

async function show(page: Page, { path, heading, scenario, before, open, fixed }: TestedPage) {
  await before?.(page);
  await useScenario(page, scenario ?? customer);
  await page.goto(path);
  if (!scenario?.hang) await ready(page, heading);
  if (open) {
    await open(page);
    await settled(page);
  }
  if (!fixed) await showEverything(page);
}

/** Makes the window as tall as the page, so that nothing is below the edge. */
async function showEverything(page: Page): Promise<void> {
  const { width, height } = page.viewportSize() ?? { width: 0, height: 0 };
  const needed = await page.evaluate(() => document.documentElement.scrollHeight);
  await page.setViewportSize({ width, height: Math.max(height, needed) });
}

/**
 * Waits until everything in the window that has a picture shows it. A picture further down is loaded only when the window has
 * grown, so `ready` cannot wait for it. A product without a picture is drawn by the page and is not waited for.
 */
async function picturesShown(page: Page): Promise<void> {
  const missing = () =>
    page.evaluate(() =>
      [...document.images]
        .filter((image) => {
          const { top, bottom } = image.getBoundingClientRect();
          const isInView = image.checkVisibility() && bottom > 0 && top < innerHeight;
          return isInView && !(image.complete && image.naturalWidth > 0);
        })
        .map((image) => image.currentSrc.slice(0, 80) || image.alt),
    );
  await expect.poll(missing, 'pictures that are not there').toEqual([]);
  // Loaded is not yet drawn: `decoding="async"` lets the page appear first.
  await page.evaluate(() =>
    Promise.all(
      [...document.images].filter((one) => one.naturalWidth > 0).map((one) => one.decode()),
    ),
  );
}

/**
 * For a page with an open menu. `region`: Material puts menus at the end of the document, outside of every landmark; that is
 * a rule of good practice, not of WCAG. `target-size`: it measures the half covered buttons behind the menu, which nobody
 * can press; the size of the entries is checked by `expectTouchTargets`.
 */
export const inMenu = { fixed: true, skippedRules: ['region', 'target-size'] };
