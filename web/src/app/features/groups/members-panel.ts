import { Component, computed, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable, filter, map, switchMap } from 'rxjs';
import { GroupsApi } from '../../core/api/groups-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { Group, User } from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { AddMemberDialog, AddMemberResult } from './add-member-dialog';
import { Notifier } from '../../shared/notifier';

import { Avatar } from '../../shared/avatar';
import { APP_CONFIG } from '../../core/config/app-config';
import { Sharing } from '../../core/files/sharing';

/**
 * The group's members: anyone adds people by e-mail and can leave; the manager also removes members
 * and hands the group over to someone else.
 */
@Component({
  selector: 'app-members-panel',
  imports: [MatListModule, MatMenuModule, MatIconModule, MatButtonModule, TranslocoPipe, Avatar],
  template: `
    <!-- Same pattern as the expenses tab: a labelled button on wide screens, a round "+" on phones. -->
    <div class="toolbar">
      <p class="hint">{{ 'members.hint' | transloco }}</p>
      <button mat-flat-button class="add-wide" type="button" [disabled]="adding()" (click)="add()">
        <mat-icon>person_add</mat-icon>
        {{ 'members.add' | transloco }}
      </button>
      <button
        mat-mini-fab
        class="add-compact"
        type="button"
        [disabled]="adding()"
        (click)="add()"
        [attr.aria-label]="'members.add' | transloco"
      >
        <mat-icon>person_add</mat-icon>
      </button>
    </div>

    <div class="invite">
      <button mat-stroked-button type="button" class="invite-link" (click)="shareInvite()">
        <mat-icon>share</mat-icon>
        {{ 'members.inviteLink' | transloco }}
      </button>
      @if (isManager()) {
        <button mat-button type="button" class="reset-link" (click)="resetInvite()">
          {{ 'members.resetLink' | transloco }}
        </button>
      }
    </div>

    <mat-list>
      @for (member of group().members; track member.id) {
        <mat-list-item>
          <app-avatar
            matListItemAvatar
            [path]="'users/' + member.id"
            [photoId]="member.photoId"
            [name]="member.name"
          />
          <span matListItemTitle>
            {{ member.name }}
            @if (member.id === me()) {
              <span class="you">{{ 'members.you' | transloco }}</span>
            }
            @if (member.id === group().ownerUserId) {
              <span class="badge">{{ 'members.manager' | transloco }}</span>
            }
            @if (member.isDeleted) {
              <span class="badge deleted">{{ 'members.deleted' | transloco }}</span>
            } @else if (member.emailConfirmed === false) {
              <span class="badge pending">{{ 'members.notVerified' | transloco }}</span>
            }
          </span>
          @if (member.email) {
            <span matListItemLine>{{ member.email }}</span>
          }
          @if (member.id === me() || isManager()) {
            <button
              matListItemMeta
              mat-icon-button
              type="button"
              [matMenuTriggerFor]="memberMenu"
              [matMenuTriggerData]="{ member }"
              [attr.aria-label]="'members.options' | transloco: { name: member.name }"
            >
              <mat-icon>more_vert</mat-icon>
            </button>
          }
        </mat-list-item>
      }
    </mat-list>

    <mat-menu #memberMenu="matMenu">
      <ng-template matMenuContent let-member="member">
        @if (member.id === me()) {
          <button mat-menu-item type="button" (click)="leave()">
            <mat-icon>logout</mat-icon>
            <span>{{ 'members.leave' | transloco }}</span>
          </button>
        } @else {
          <!-- Someone who deleted their account can't manage anything. -->
          @if (!member.isDeleted) {
            <button mat-menu-item type="button" (click)="makeManager(member)">
              <mat-icon>manage_accounts</mat-icon>
              <span>{{ 'members.makeManager' | transloco }}</span>
            </button>
          }
          <button mat-menu-item type="button" (click)="remove(member)">
            <mat-icon>person_remove</mat-icon>
            <span>{{ 'members.remove' | transloco }}</span>
          </button>
        }
      </ng-template>
    </mat-menu>
  `,
  styles: `
    :host {
      display: block;
      padding-top: 16px;
    }
    .toolbar {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 8px;
    }
    .invite {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
      margin-bottom: 8px;
    }
    .hint {
      margin: 0;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
    }
    .add-wide,
    .add-compact {
      flex-shrink: 0;
    }
    .add-compact {
      --mat-fab-small-container-color: var(--mat-sys-primary);
      --mat-fab-small-foreground-color: var(--mat-sys-on-primary);
      --mat-fab-small-state-layer-color: var(--mat-sys-on-primary);
      display: none;
    }
    @media (max-width: 599px) {
      .add-wide {
        display: none;
      }
      .add-compact {
        display: inline-flex;
      }
    }
    .badge {
      margin-left: 8px;
      padding: 2px 8px;
      border-radius: 8px;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
      font: var(--mat-sys-label-small);
    }
    /* Amber: waiting for the person to sign up. */
    .badge.pending {
      background: light-dark(#fdecc8, #5c4100);
      color: light-dark(#6b4500, #ffdea6);
    }
    /* Grey: the person deleted their account. */
    .badge.deleted {
      background: var(--mat-sys-surface-container-highest);
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class MembersPanel {
  private readonly groupsApi = inject(GroupsApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly language = inject(LanguageService);
  private readonly sharing = inject(Sharing);
  private readonly webUrl = inject(APP_CONFIG).webUrl;

  readonly group = input.required<Group>();
  /** The group changed and here is its new state. */
  readonly groupChange = output<Group>();
  /** The group changed: fetch it again. */
  readonly reload = output<void>();
  /** The current user left the group (or it was deleted with them as its last member). */
  readonly left = output<void>();

  protected readonly me = computed(() => this.auth.currentUser()?.id);
  protected readonly isManager = computed(() => this.group().ownerUserId === this.me());

  protected readonly adding = signal(false);

  /**
   * Shares the group's invite link through the phone's share sheet (WhatsApp, Telegram…), or copies
   * it where there is none. Whoever opens it joins the group.
   */
  protected shareInvite(): void {
    const group = this.group();
    this.groupsApi.invite(group.id).subscribe({
      next: async ({ code }) => {
        const outcome = await this.sharing.shareLink(
          this.language.translate('members.inviteShareTitle', { name: group.name }),
          this.language.translate('members.inviteShareText', { name: group.name }),
          `${this.webUrl}/join/${code}`,
        );
        if (outcome === 'copied') {
          this.notify('members.linkCopied');
        }
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  /** A new link, for when the old one went somewhere it shouldn't. Manager only. */
  protected resetInvite(): void {
    const group = this.group();
    this.confirm(
      {
        title: this.language.translate('members.resetLinkTitle'),
        message: this.language.translate('members.resetLinkMessage'),
        confirmLabel: this.language.translate('members.resetLink'),
      },
      () => this.groupsApi.resetInvite(group.id),
    ).subscribe({
      next: () => this.notify('members.linkReset'),
      error: (error: unknown) => this.showError(error),
    });
  }

  /** Asks for the e-mail; people without an account are invited by e-mail. */
  protected add(): void {
    this.dialog
      .open<AddMemberDialog, void, AddMemberResult>(AddMemberDialog)
      .afterClosed()
      .pipe(
        filter(
          (result): result is AddMemberResult => typeof result === 'object' && result !== null,
        ),
        switchMap((result) => {
          this.adding.set(true);
          return this.groupsApi
            .addMember(this.group().id, result.email, result.name)
            .pipe(map((group) => ({ group, email: result.email.toLowerCase() })));
        }),
      )
      .subscribe({
        next: ({ group, email }) => {
          this.adding.set(false);
          this.groupChange.emit(group);
          const added = group.members.find((member) => member.email === email);
          if (added?.emailConfirmed === false) {
            this.notifier.success(this.language.translate('members.invited', { email }));
          } else {
            this.notify('members.added');
          }
        },
        error: (error: unknown) => {
          this.adding.set(false);
          // 400: already in the group. 404: in a demo copy, only its own people can be added.
          this.notifier.error(
            this.language.translate(
              errorKey(error, { 400: 'members.alreadyMember', 404: 'members.userNotFound' }),
            ),
          );
        },
      });
  }

  protected leave(): void {
    const group = this.group();
    const message =
      group.members.length === 1
        ? 'members.leaveLastMessage'
        : this.isManager()
          ? 'members.leaveManagerMessage'
          : 'members.leaveMessage';

    this.confirm(
      {
        title: this.language.translate('members.leaveTitle', { name: group.name }),
        message: this.language.translate(message),
        confirmLabel: this.language.translate('members.leave'),
      },
      () => this.groupsApi.removeMember(group.id, this.me()!),
    ).subscribe({
      next: () => this.left.emit(),
      error: (error: unknown) => this.showError(error, 'members.hasBalanceSelf'),
    });
  }

  protected remove(member: User): void {
    this.confirm(
      {
        title: this.language.translate('members.removeTitle', { name: member.name }),
        message: this.language.translate('members.removeMessage'),
        confirmLabel: this.language.translate('members.remove'),
      },
      () => this.groupsApi.removeMember(this.group().id, member.id),
    ).subscribe({
      next: () => {
        this.reload.emit();
        this.notify('members.removed');
      },
      error: (error: unknown) => this.showError(error, 'members.hasBalance'),
    });
  }

  protected makeManager(member: User): void {
    this.confirm(
      {
        title: this.language.translate('members.makeManagerTitle', { name: member.name }),
        message: this.language.translate('members.makeManagerMessage'),
        confirmLabel: this.language.translate('members.makeManager'),
      },
      () => this.groupsApi.transferOwnership(this.group().id, member.id),
    ).subscribe({
      next: (group) => {
        this.groupChange.emit(group);
        this.notify('members.managerChanged');
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  /** Asks first; only a confirmed action is sent. */
  private confirm<T>(data: ConfirmDialogData, action: () => Observable<T>): Observable<T> {
    return this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, { data })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(action),
      );
  }

  private notify(key: string): void {
    this.notifier.success(this.language.translate(key));
  }

  /** 409: the person still owes or is owed money. */
  private showError(error: unknown, conflictKey?: string): void {
    this.notifier.error(
      this.language.translate(errorKey(error, conflictKey ? { 409: conflictKey } : {})),
    );
  }
}
