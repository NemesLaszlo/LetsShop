import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Sheets } from './sheets';

@Component({ template: '<button type="button" (click)="ref.close(data)">Take it</button>' })
class Choice {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly data = inject<string>(DIALOG_DATA);
}

it('opens at its edge with a name and answers with what was chosen', () => {
  const options = { label: 'Choose', from: 'bottom', data: 'red' } as const;
  const sheet = TestBed.inject(Sheets).open<string, string, Choice>(Choice, options);
  const closed = vi.fn();
  sheet.closed.subscribe(closed);
  TestBed.tick();
  const dialog = document.querySelector('.app-sheet.from-bottom [role="dialog"]');
  expect(dialog?.getAttribute('aria-label')).toBe('Choose');
  dialog?.querySelector('button')?.click();
  expect(closed).toHaveBeenCalledExactlyOnceWith('red');
});
