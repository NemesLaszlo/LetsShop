import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { ToastService } from '@services/toast/toast.service';
import { Download, OwnDataApi } from '../../api/own-data-api';
import { AppError } from '../../core/http/app-error';
import { OwnDataSection } from './own-data-section';

describe('OwnDataSection', () => {
  const download = vi.fn<() => Subject<Download>>();
  const failed = vi.fn();
  let answer: Subject<Download>;
  let button: HTMLButtonElement;
  let saved: string[];

  beforeEach(async () => {
    failed.mockClear();
    download.mockReset().mockImplementation(() => (answer = new Subject()));
    saved = [];
    // jsdom has neither addresses for files nor downloads.
    URL.createObjectURL = () => 'blob:data';
    URL.revokeObjectURL = () => undefined;
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      saved.push(`${this.href} as ${this.download}`);
    });
    TestBed.configureTestingModule({
      providers: [
        { provide: OwnDataApi, useValue: { download } },
        { provide: ToastService, useValue: { failed } },
      ],
    });
    const fixture = TestBed.createComponent(OwnDataSection);
    await fixture.whenStable();
    button = (fixture.nativeElement as HTMLElement).querySelector('button')!;
  });
  afterEach(() => vi.restoreAllMocks());

  it('saves the file, and asks only once while it waits', () => {
    button.click();
    button.click();
    expect(download).toHaveBeenCalledOnce();
    answer.next({ name: 'my-data.zip', content: new Blob() });
    answer.complete();
    expect(saved).toEqual(['blob:data as my-data.zip']);
    button.click();
    expect(download).toHaveBeenCalledTimes(2);
  });

  it('says when it failed, and can be tried again', () => {
    const error = new AppError('offline');
    button.click();
    answer.error(error);
    expect(failed).toHaveBeenCalledExactlyOnceWith(error);
    expect(saved).toEqual([]);
    button.click();
    expect(download).toHaveBeenCalledTimes(2);
  });
});
