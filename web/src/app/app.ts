import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { IS_NATIVE_APP, OpeningAnimation } from './core/opening/opening-animation';

/**
 * App shell: top bar with the current user, and the routed page below. In the mobile app, the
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
    OpeningAnimation,
  ],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly showOpening = signal(inject(IS_NATIVE_APP));

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
