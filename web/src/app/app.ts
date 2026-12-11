import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink, RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from './core/auth/auth.service';
import { LANGUAGES, LanguageService } from './core/i18n/language';
import { IS_NATIVE_APP, OpeningAnimation } from './core/opening/opening-animation';
import { ThemeService } from './core/theme/theme';

/**
 * App shell: top bar with the link to the settings (or the language menu when logged out), and the routed page below. In the mobile app, the
 * opening animation plays on top of it at launch.
 */
import { Avatar } from './shared/avatar';

import { MatProgressBarModule } from '@angular/material/progress-bar';
import { ServerWait } from './core/http/server-wait';
@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatTooltipModule,
    TranslocoPipe,
    OpeningAnimation,
    Avatar,
    MatProgressBarModule,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly serverWait = inject(ServerWait);
  protected readonly languages = LANGUAGES;
  protected readonly showOpening = signal(inject(IS_NATIVE_APP));

  constructor() {
    // Applies the saved light/dark choice as soon as the app starts.
    inject(ThemeService);
  }
}
