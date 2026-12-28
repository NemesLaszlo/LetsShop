import { expect, Page, test } from '@playwright/test';
import {
  expectAccessible,
  expectNoSidewaysScroll,
  expectNothingCutOff,
  expectReachableWithKeyboard,
  expectRoomForWiderLetters,
  expectTouchTargets,
} from './checks';

// Each check runs on a page that is right, and then on one with the mistake that it is there for.

async function show(page: Page, body: string): Promise<void> {
  await page.setContent(
    `<!doctype html><html lang="en"><head><title>Test</title>
      <meta name="viewport" content="width=device-width, initial-scale=1" /></head>
      <body style="margin: 0"><app-root><main><h1>Test</h1>${body}</main></app-root></body></html>`,
  );
}

const button = (style: string, name = 'Save') =>
  `<button type="button" style="${style}">${name}</button>`;

test('notices a page that scrolls sideways', async ({ page }) => {
  await show(page, '<div style="width: 100%">Fits</div>');
  await expectNoSidewaysScroll(page);
  await show(page, '<div style="width: 3000px">Too wide</div>');
  await expect(expectNoSidewaysScroll(page)).rejects.toThrow();
});

test('notices a text that is cut off', async ({ page }) => {
  const box = (style: string) =>
    `<div style="width: 60px; overflow: hidden; white-space: nowrap; ${style}">Much too long for this</div>`;
  await show(page, box('text-overflow: ellipsis'));
  await expectNothingCutOff(page);
  await show(page, box(''));
  await expect(expectNothingCutOff(page)).rejects.toThrow();
});

test('notices a button that has no room for wider letters', async ({ page }) => {
  const save = 'Save all changes';
  await show(page, button('width: 200px', save));
  await expectRoomForWiderLetters(page);
  await show(page, button('width: 120px; white-space: nowrap', save));
  await expect(expectRoomForWiderLetters(page)).rejects.toThrow(/Save all changes/);
});

test('notices something that a screen reader cannot name', async ({ page }) => {
  await show(page, button(''));
  await expectAccessible(page);
  await show(page, button('', ''));
  await expect(expectAccessible(page)).rejects.toThrow(/button-name/);
});

test('notices a button that is too small for a finger', async ({ page }) => {
  await show(page, button('width: 60px; height: 44px'));
  await expectTouchTargets(page);
  await show(page, button('width: 60px; height: 30px'));
  await expect(expectTouchTargets(page)).rejects.toThrow(/60x30/);
});

test('notices a button that is large but half covered', async ({ page }) => {
  await show(
    page,
    `${button('width: 60px; height: 44px; display: block')}
     <div style="position: relative; margin-top: -16px; height: 16px; background: #fff"></div>`,
  );
  await expect(expectTouchTargets(page)).rejects.toThrow(/60x44/);
});

test('notices a bar that covers the button above the keyboard', async ({ page }) => {
  const form = `<label>City <input /></label><div style="height: 600px"></div>${button('height: 44px')}`;
  const check = () =>
    expectReachableWithKeyboard(
      page,
      page.getByRole('textbox', { name: 'City' }),
      page.getByRole('button', { name: 'Save' }),
    );
  await show(page, form);
  await check();
  const bar = 'position: fixed; bottom: 0; left: 0; right: 0; height: 80px; background: #fff';
  await show(page, `${form}<div style="${bar}">Total</div>`);
  await expect(check()).rejects.toThrow(/Something lies over it/);
});
