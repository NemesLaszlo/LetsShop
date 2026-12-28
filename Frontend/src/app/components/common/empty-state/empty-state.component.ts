import { Component, input } from '@angular/core';
import { MatIcon } from '@angular/material/icon';

/** A page or a part of it that has nothing to show: empty, an error, no connection. Actions go between the tags. */
@Component({
  selector: 'app-empty-state',
  imports: [MatIcon],
  templateUrl: './empty-state.component.html',
  styleUrl: './empty-state.component.scss',
})
export class EmptyStateComponent {
  readonly heading = input.required<string>();
  readonly text = input<string>();
  readonly icon = input<string>();
}
