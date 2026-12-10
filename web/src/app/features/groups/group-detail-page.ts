import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter, switchMap } from 'rxjs';
import { GroupsApi } from '../../core/api/groups-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { Group } from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { PromptDialog, PromptDialogData } from '../../shared/prompt-dialog';
import { CurrencyDialog, CurrencyDialogData } from './currency-dialog';
import { ExpensesPanel } from '../expenses/expenses-panel';
import { MembersDialog, MembersDialogData } from './members-dialog';
import { Notifier } from '../../shared/notifier';

/** One group: its expenses; the members and the balances open in dialogs. */
@Component({
  selector: 'app-group-detail-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatProgressBarModule,
    MatTooltipModule,
    TranslocoPipe,
    ExpensesPanel,
  ],
  templateUrl: './group-detail-page.html',
  styleUrl: './group-detail-page.scss',
})
export class GroupDetailPage {
  private readonly groupsApi = inject(GroupsApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);

  /** The :groupId route parameter, bound by withComponentInputBinding. */
  readonly groupId = input.required<string>();

  protected readonly group = rxResource({
    params: () => this.groupId(),
    stream: ({ params: id }) => this.groupsApi.get(id),
  });

  protected readonly isManager = computed(
    () => this.group.hasValue() && this.group.value().ownerUserId === this.auth.currentUser()?.id,
  );

  protected readonly notFound = computed(() => {
    const error = this.group.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly errorKey = errorKey;

  protected openMembers(): void {
    const data: MembersDialogData = {
      group: computed(() => this.group.value()!),
      groupChange: (group) => this.onGroupChanged(group),
      reload: () => this.group.reload(),
      left: () => this.onLeft(),
    };
    this.dialog.open<MembersDialog, MembersDialogData>(MembersDialog, {
      data,
      autoFocus: false,
      maxWidth: '95vw',
    });
  }

  /** The members dialog returns the updated group; no need to fetch it again. */
  protected onGroupChanged(group: Group): void {
    this.group.set(group);
  }

  protected onLeft(): void {
    this.notify('members.leftGroup');
    void this.router.navigate(['/groups']);
  }

  protected rename(group: Group): void {
    this.dialog
      .open<PromptDialog, PromptDialogData, string>(PromptDialog, {
        data: {
          title: this.language.translate('group.renameTitle'),
          label: this.language.translate('group.nameLabel'),
          value: group.name,
        },
      })
      .afterClosed()
      .pipe(
        filter((name): name is string => !!name && name !== group.name),
        switchMap((name) => this.groupsApi.update(group.id, { name, currency: group.currency })),
      )
      .subscribe({
        next: (updated) => {
          this.group.set(updated);
          this.notify('group.renamed');
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  protected changeCurrency(group: Group): void {
    this.dialog
      .open<CurrencyDialog, CurrencyDialogData, string>(CurrencyDialog, {
        data: { currency: group.currency },
      })
      .afterClosed()
      .pipe(
        filter((currency): currency is string => !!currency && currency !== group.currency),
        switchMap((currency) => this.groupsApi.update(group.id, { name: group.name, currency })),
      )
      .subscribe({
        next: (updated) => {
          this.group.set(updated);
          this.notify('group.currencyChanged');
        },
        error: (error: unknown) =>
          this.notifier.error(
            this.language.translate(errorKey(error, { 409: 'group.currencyLocked' })),
          ),
      });
  }

  protected delete(group: Group): void {
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data: {
          title: this.language.translate('group.deleteTitle', { name: group.name }),
          message: this.language.translate('group.deleteMessage'),
          confirmLabel: this.language.translate('group.delete'),
        },
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.groupsApi.delete(group.id)),
      )
      .subscribe({
        next: () => {
          this.notify('group.deleted');
          void this.router.navigate(['/groups']);
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  private notify(key: string): void {
    this.notifier.success(this.language.translate(key));
  }

  private showError(error: unknown): void {
    this.notifier.error(this.language.translate(errorKey(error)));
  }
}
