import { Component, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatDialog } from '@angular/material/dialog';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatSnackBar } from '@angular/material/snack-bar';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable, filter, switchMap } from 'rxjs';
import { GroupsApi } from '../../core/api/groups-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { Group, User } from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';

/**
 * The group's members: anyone adds people by e-mail and can leave; the manager also removes members
 * and hands the group over to someone else.
 */
@Component({
  selector: 'app-members-panel',
  imports: [
    ReactiveFormsModule,
    MatListModule,
    MatMenuModule,
    MatIconModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    TranslocoPipe,
  ],
  template: `
    <form class="add-form" [formGroup]="form" (ngSubmit)="add()">
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>{{ 'members.addLabel' | transloco }}</mat-label>
        <input matInput type="email" formControlName="email" placeholder="bob@quites.dev" />
        @if (email.touched && email.invalid) {
          <mat-error>{{ 'common.invalidEmail' | transloco }}</mat-error>
        }
        @if (error(); as key) {
          <mat-hint class="hint-error">{{ key | transloco }}</mat-hint>
        } @else {
          <mat-hint>{{ 'members.hint' | transloco }}</mat-hint>
        }
      </mat-form-field>
      <button mat-flat-button type="submit" [disabled]="adding()">
        <mat-icon>person_add</mat-icon>
        {{ 'members.add' | transloco }}
      </button>
    </form>

    <mat-list>
      @for (member of group().members; track member.id) {
        <mat-list-item>
          <mat-icon matListItemIcon>person</mat-icon>
          <span matListItemTitle>
            {{ member.name }}
            @if (member.id === me()) {
              <span class="you">{{ 'members.you' | transloco }}</span>
            }
            @if (member.id === group().ownerUserId) {
              <span class="badge">{{ 'members.manager' | transloco }}</span>
            }
          </span>
          <span matListItemLine>{{ member.email }}</span>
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
          <button mat-menu-item type="button" (click)="makeManager(member)">
            <mat-icon>manage_accounts</mat-icon>
            <span>{{ 'members.makeManager' | transloco }}</span>
          </button>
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
    .add-form {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      gap: 12px;
      margin-bottom: 16px;
    }
    .add-form mat-form-field {
      flex: 1;
      min-width: 220px;
    }
    .add-form button {
      height: 56px;
    }
    .hint-error {
      color: var(--mat-sys-error);
    }
    .you {
      margin-left: 4px;
      color: var(--mat-sys-on-surface-variant);
    }
    .badge {
      margin-left: 8px;
      padding: 2px 8px;
      border-radius: 8px;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
      font: var(--mat-sys-label-small);
    }
  `,
})
export class MembersPanel {
  private readonly groupsApi = inject(GroupsApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly language = inject(LanguageService);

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
  /** Translation key of the error to show, so it follows language changes. */
  protected readonly error = signal<string | null>(null);
  protected readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
  });
  protected readonly email = this.form.controls.email;

  protected add(): void {
    if (this.email.invalid) {
      this.email.markAsTouched();
      return;
    }

    this.adding.set(true);
    this.error.set(null);

    this.groupsApi.addMember(this.group().id, this.email.value.trim()).subscribe({
      next: (group) => {
        this.groupChange.emit(group);
        this.email.reset();
        this.adding.set(false);
        this.snackBar.open(this.language.translate('members.added'), undefined, {
          duration: 3000,
        });
      },
      error: (error: unknown) => {
        // 404: no account uses this email. 400: the domain rejected it (already a member).
        this.error.set(
          errorKey(error, { 404: 'members.userNotFound', 400: 'members.alreadyMember' }),
        );
        this.adding.set(false);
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
    this.snackBar.open(this.language.translate(key), undefined, { duration: 3000 });
  }

  /** 409: the person still owes or is owed money. */
  private showError(error: unknown, conflictKey?: string): void {
    this.snackBar.open(
      this.language.translate(errorKey(error, conflictKey ? { 409: conflictKey } : {})),
      this.language.translate('common.dismiss'),
    );
  }
}
