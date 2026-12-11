import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { EMPTY } from 'rxjs';
import { GroupsApi } from '../../core/api/groups-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { Notifier } from '../../shared/notifier';

const PENDING_KEY = 'quites.pendingInvite';

/**
 * Remembers an invite opened while logged out, so that signing up (which ends on the e-mail code page,
 * not back here) can still bring the person to it.
 */
export function rememberPendingInvite(code: string): void {
  try {
    localStorage.setItem(PENDING_KEY, code);
  } catch {
    // Private mode: they just open the link again after signing up.
  }
}

/** The invite opened before logging in, if any, forgotten once read. */
export function takePendingInvite(): string | null {
  try {
    const code = localStorage.getItem(PENDING_KEY);
    localStorage.removeItem(PENDING_KEY);
    return code;
  } catch {
    return null;
  }
}

/** /join/:code, the invite link shared on WhatsApp: shows the group and joins it. */
@Component({
  selector: 'app-join-page',
  imports: [RouterLink, MatButtonModule, MatIconModule, MatProgressBarModule, TranslocoPipe],
  template: `
    <section class="card">
      <mat-icon class="hero" aria-hidden="true">group_add</mat-icon>
      <h1>{{ 'join.title' | transloco }}</h1>
      @if (preview.isLoading()) {
        <mat-progress-bar mode="indeterminate" [attr.aria-label]="'join.loading' | transloco" />
      } @else if (invalid()) {
        <p role="alert">{{ 'join.invalid' | transloco }}</p>
        <a mat-button routerLink="/groups">{{ 'group.back' | transloco }}</a>
      } @else if (preview.error()) {
        <p class="error" role="alert">{{ errorKey(preview.error()) | transloco }}</p>
      } @else if (preview.hasValue()) {
        @let group = preview.value();
        <p class="message">{{ 'join.message' | transloco: { name: group.name } }}</p>
        <p class="members">{{ 'join.members' | transloco: { count: group.memberCount } }}</p>
        @if (group.alreadyMember) {
          <p>{{ 'join.alreadyMember' | transloco }}</p>
          <a mat-flat-button [routerLink]="['/groups', group.groupId]">
            {{ 'join.open' | transloco }}
          </a>
        } @else {
          <button
            mat-flat-button
            type="button"
            class="join"
            [disabled]="joining()"
            (click)="join()"
          >
            {{ 'join.join' | transloco }}
          </button>
        }
      }
    </section>
  `,
  styles: `
    .card {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      max-width: 420px;
      margin: 32px auto;
      text-align: center;
    }
    .hero {
      width: 56px;
      height: 56px;
      font-size: 56px;
      color: var(--mat-sys-primary);
    }
    h1 {
      margin: 0;
      font: var(--mat-sys-headline-small);
    }
    .message {
      font: var(--mat-sys-title-medium);
      margin: 8px 0 0;
    }
    .members {
      margin: 0 0 8px;
      color: var(--mat-sys-on-surface-variant);
    }
    mat-progress-bar {
      width: 100%;
    }
    .error {
      color: var(--mat-sys-error);
    }
  `,
})
export class JoinPage {
  private readonly groupsApi = inject(GroupsApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);
  private readonly language = inject(LanguageService);

  /** The :code route parameter, bound by withComponentInputBinding. */
  readonly code = input.required<string>();

  protected readonly errorKey = errorKey;
  protected readonly joining = signal(false);

  protected readonly preview = rxResource({
    params: () => this.code(),
    stream: ({ params: code }) => {
      if (!this.auth.hasValidSession()) {
        // Log in (or sign up) first, then come back here.
        rememberPendingInvite(code);
        void this.router.navigate(['/login'], { queryParams: { returnUrl: `/join/${code}` } });
        return EMPTY;
      }
      return this.groupsApi.previewInvite(code);
    },
  });

  protected readonly invalid = computed(() => {
    const error = this.preview.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected join(): void {
    this.joining.set(true);
    this.groupsApi.join(this.code()).subscribe({
      next: (group) => {
        takePendingInvite();
        this.notifier.success(this.language.translate('join.joined'));
        void this.router.navigate(['/groups', group.id]);
      },
      error: (error: unknown) => {
        this.joining.set(false);
        this.notifier.error(this.language.translate(errorKey(error, { 404: 'join.invalid' })));
      },
    });
  }
}
