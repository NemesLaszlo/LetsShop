import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { ConfirmService } from './confirm.service';
import { formDialog } from './form-dialog';

@Component({ template: '' })
class Question {}

describe('a dialog that is closing', () => {
  it('keeps its first result', async () => {
    const dialog = TestBed.inject(MatDialog).open<Question, void, boolean>(Question, formDialog);
    const result = firstValueFrom(dialog.afterClosed());
    dialog.close(true);
    dialog.close();
    expect(await result).toBe(true);
  });

  it('does not keep the next one open', async () => {
    for (const answer of [true, false]) {
      const dialog = TestBed.inject(MatDialog).open<Question, void, boolean>(Question, formDialog);
      dialog.close(answer);
      expect(await firstValueFrom(dialog.afterClosed())).toBe(answer);
    }
  });

  it('stays with "yes" when a question is confirmed', async () => {
    const answer = TestBed.inject(ConfirmService).ask({ title: 'Go?', text: '', confirm: 'Go' });
    const [dialog] = TestBed.inject(MatDialog).openDialogs;
    dialog.close(true);
    dialog.close();
    expect(await answer).toBe(true);
  });
});
