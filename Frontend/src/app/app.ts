import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { PageFocusService } from '@services/page-focus/page-focus.service';
import { Theme } from './core/theme';
import { VisibleArea } from './core/visible-area';
import { registerIcons } from './shared/icons';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {
  constructor() {
    registerIcons();
    // Applies the chosen colors, also on the pages without the footer that offers the choice.
    inject(Theme);
    inject(PageFocusService).start();
    inject(VisibleArea);
  }
}
