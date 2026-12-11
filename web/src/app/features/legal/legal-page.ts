import { Component, computed, inject, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language';
import { CONTACT_EMAIL, DELETION, LAST_UPDATED, PRIVACY, legalLanguage } from './legal-content';

/**
 * Public pages (no login needed) for the store listing: /privacy and /delete-account. The route says
 * which one (`data.page`); the text follows the app's language.
 */
@Component({
  selector: 'app-legal-page',
  imports: [RouterLink, MatButtonModule, MatIconModule, TranslocoPipe],
  template: `
    <article>
      <a
        mat-button
        [routerLink]="auth.isAuthenticated() ? '/settings' : '/login'"
        class="back-link"
      >
        <mat-icon>arrow_back</mat-icon>
        {{ 'legal.back' | transloco }}
      </a>
      <p class="app">Quites</p>
      <h1>{{ content().title }}</h1>
      <p class="intro">{{ content().intro }}</p>
      @for (section of content().sections; track section.title) {
        <section>
          <h2>{{ section.title }}</h2>
          @for (paragraph of section.paragraphs; track $index) {
            <p>{{ paragraph }}</p>
          }
        </section>
      }
      @if (page() === 'delete-account') {
        <a mat-flat-button [routerLink]="auth.isAuthenticated() ? '/settings' : '/login'">
          {{ 'legal.goDelete' | transloco }}
        </a>
      }
      <p class="meta">
        {{ 'legal.updated' | transloco: { date: updated } }} ·
        <a [href]="'mailto:' + email">{{ email }}</a>
      </p>
    </article>
  `,
  styles: `
    article {
      max-width: 720px;
      margin: 0 auto;
    }
    .back-link {
      margin: -8px 0 8px -12px;
    }
    .app {
      margin: 0;
      color: var(--mat-sys-primary);
      font: var(--mat-sys-title-medium);
    }
    h1 {
      margin: 0 0 12px;
      font: var(--mat-sys-headline-medium);
    }
    .intro {
      font: var(--mat-sys-body-large);
    }
    section {
      margin: 12px 0;
      padding: 16px 20px;
      border-radius: var(--quites-radius-card);
      background: var(--quites-card-background);
    }
    h2 {
      margin: 0 0 8px;
      font: var(--mat-sys-title-medium);
    }
    section p {
      margin: 6px 0;
      line-height: 1.5;
    }
    .meta {
      margin-top: 24px;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }
  `,
})
export class LegalPage {
  protected readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);

  /** Route data: which page this is. */
  readonly page = input<'privacy' | 'delete-account'>('privacy');

  protected readonly email = CONTACT_EMAIL;
  protected readonly updated = LAST_UPDATED.split('-').reverse().join('/');

  protected readonly content = computed(() => {
    const language = legalLanguage(this.language.language());
    return (this.page() === 'privacy' ? PRIVACY : DELETION)[language];
  });
}
