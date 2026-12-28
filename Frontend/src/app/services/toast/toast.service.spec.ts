import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AppError } from '../../core/http/app-error';
import { ToastService } from './toast.service';

describe('ToastService', () => {
  it('lets a success disappear and an error stay until it is closed', () => {
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    const toastService = TestBed.inject(ToastService);
    toastService.done('Saved');
    expect(open).toHaveBeenLastCalledWith('Saved', undefined, { duration: 4000 });
    toastService.failed(new AppError('conflict', 'Too late.'));
    expect(open).toHaveBeenLastCalledWith('Too late.', 'Close', { politeness: 'assertive' });
  });

  it('runs the action of its button', () => {
    const run = vi.fn();
    TestBed.inject(ToastService).done('Added', { label: 'Open basket', run });
    expect(run).not.toHaveBeenCalled();
    TestBed.inject(MatSnackBar)._openedSnackBarRef?.dismissWithAction();
    expect(run).toHaveBeenCalledOnce();
  });

  it('names the request, so that somebody can find it in the log', () => {
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open');
    TestBed.inject(ToastService).failed(new AppError('server', 'It broke.', { requestId: 'abc' }));
    expect(open.mock.lastCall?.[0]).toContain('Request: abc');
  });
});
