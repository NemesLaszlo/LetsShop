import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { Location } from '@angular/common';
import { SpyLocation } from '@angular/common/testing';
import { ApplicationRef, Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatButtonHarness } from '@angular/material/button/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { MatDialogHarness } from '@angular/material/dialog/testing';
import { stayOpenWhile } from '../../shared/dialog/stay-open';
import { DialogService } from './dialog.service';

let dialog: MatDialogRef<Question, string>;
let isBusy: boolean;

@Component({ template: '' })
class Question {
  constructor() {
    dialog = inject<MatDialogRef<Question, string>>(MatDialogRef);
    stayOpenWhile(() => isBusy);
  }
}

describe('open', () => {
  beforeEach(() => {
    isBusy = false;
    TestBed.configureTestingModule({ providers: [{ provide: Location, useClass: SpyLocation }] });
  });
  const goBack = () => (TestBed.inject(Location) as SpyLocation).simulateUrlPop('/before');

  const escape = () =>
    document.body.dispatchEvent(new KeyboardEvent('keydown', { keyCode: 27, bubbles: true }));

  async function ask(): Promise<Promise<string | undefined>[]> {
    const answer = TestBed.inject(DialogService).open<string>(Question, {});
    await TestBed.inject(ApplicationRef).whenStable();
    // In a list, because an async function would wait for the answer itself.
    return [answer];
  }

  it('gives the result of the dialog', async () => {
    const [answer] = await ask();
    dialog.close('yes');
    expect(await answer).toBe('yes');
  });

  it('gives nothing after Escape', async () => {
    const [answer] = await ask();
    escape();
    expect(await answer).toBeUndefined();
  });

  it('keeps the result when Escape follows while the dialog closes', async () => {
    const [answer] = await ask();
    dialog.close('yes');
    escape();
    expect(await answer).toBe('yes');
  });

  it('is canceled by the back button', async () => {
    const [answer] = await ask();
    goBack();
    expect(await answer).toBeUndefined();
  });

  it('is closed only by a result while it is busy', async () => {
    const [answer] = await ask();
    isBusy = true;
    escape();
    goBack();
    dialog.close();
    dialog.close('saved');
    expect(await answer).toBe('saved');
  });

  it('can be canceled again after it was busy', async () => {
    const [answer] = await ask();
    isBusy = true;
    dialog.close();
    isBusy = false;
    dialog.close();
    expect(await answer).toBeUndefined();
  });
});

@Component({ template: '' })
class Page {}

describe('confirm', () => {
  const question = { title: 'Delete it?', text: 'It is gone.', confirm: 'Delete', danger: true };

  async function ask() {
    const loader = TestbedHarnessEnvironment.documentRootLoader(TestBed.createComponent(Page));
    const answer = TestBed.inject(DialogService).confirm(question);
    return { answer, dialog: await loader.getHarness(MatDialogHarness) };
  }

  it('asks with the given texts', async () => {
    const { answer, dialog } = await ask();
    expect(await dialog.getRole()).toBe('alertdialog');
    expect(await dialog.getTitleText()).toBe('Delete it?');
    const confirm = await dialog.getHarness(MatButtonHarness.with({ text: 'Delete' }));
    expect(await (await confirm.host()).hasClass('danger')).toBe(true);
    await confirm.click();
    expect(await answer).toBe(true);
  });

  it('means no when it is canceled or closed', async () => {
    const first = await ask();
    await (await first.dialog.getHarness(MatButtonHarness.with({ text: 'Cancel' }))).click();
    expect(await first.answer).toBe(false);
    const second = await ask();
    await second.dialog.close();
    expect(await second.answer).toBe(false);
  });
});

@Component({ template: '<button type="button" (click)="ref.close(data)">Take it</button>' })
class Choice {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly data = inject<string>(DIALOG_DATA);
}

describe('openSheet', () => {
  it('opens at its edge with a name and answers with what was chosen', () => {
    const options = { label: 'Choose', from: 'bottom', data: 'red' } as const;
    const sheet = TestBed.inject(DialogService).openSheet(Choice, options);
    const closed = vi.fn();
    sheet.closed.subscribe(closed);
    TestBed.tick();
    const dialog = document.querySelector('.app-sheet.from-bottom [role="dialog"]');
    expect(dialog?.getAttribute('aria-label')).toBe('Choose');
    dialog?.querySelector('button')?.click();
    expect(closed).toHaveBeenCalledExactlyOnceWith('red');
  });
});
