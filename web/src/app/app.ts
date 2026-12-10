import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from './core/auth/auth.service';
import { LANGUAGES, LanguageService } from './core/i18n/language';
import { IS_NATIVE_APP, OpeningAnimation } from './core/opening/opening-animation';

/**
 * App shell: top bar with the language menu and the current user, and the routed page below. In the mobile app, the
 * opening animation plays on top of it at launch.
 */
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
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly languages = LANGUAGES;
  protected readonly showOpening = signal(inject(IS_NATIVE_APP));

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
