import { TestBed } from '@angular/core/testing';
import { registerIcons } from '../../../shared/icons';
import { QuantityComponent } from './quantity.component';

describe('QuantityComponent', () => {
  function press(value: number, label: string, max: number | null = null): number[] {
    TestBed.runInInjectionContext(registerIcons);
    const fixture = TestBed.createComponent(QuantityComponent);
    const inputs = { name: 'Watch Cap', value, max };
    Object.entries(inputs).forEach(([name, one]) => fixture.componentRef.setInput(name, one));
    const changes: number[] = [];
    fixture.componentInstance.changed.subscribe((one) => changes.push(one));
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLElement>(`[aria-label="${label} of Watch Cap"]`)?.click();
    return changes;
  }

  it('reports one more and one fewer', () => {
    expect(press(2, 'More')).toEqual([3]);
    expect(press(2, 'Fewer')).toEqual([1]);
  });

  it('goes down at once to what is in stock', () => {
    expect(press(7, 'Fewer', 3)).toEqual([3]);
    expect(press(7, 'Fewer', 0)).toEqual([]);
  });

  it('stops at one, at the stock and at 99', () => {
    expect(press(1, 'Fewer')).toEqual([]);
    expect(press(3, 'More', 3)).toEqual([]);
    expect(press(99, 'More', 500)).toEqual([]);
  });
});
