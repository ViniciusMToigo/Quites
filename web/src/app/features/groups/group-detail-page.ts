import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter, from, switchMap } from 'rxjs';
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
import { ExpensesApi } from '../../core/api/expenses-api';
import { Sharing } from '../../core/files/sharing';
import { csvFileName, expensesCsv } from '../summary/expenses-csv';
import { SummaryDialog } from '../summary/summary-dialog';
import { todayIso } from '../expenses/expense-dialog';

import { PhotosApi } from '../../core/api/photos-api';
import { shrinkImage } from '../../core/files/shrink-image';
import { CoverPhoto } from '../../shared/cover-photo';
import { Avatar } from '../../shared/avatar';

@Component({
  selector: 'app-group-detail-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatProgressBarModule,
    TranslocoPipe,
    ExpensesPanel,
    CoverPhoto,
    Avatar,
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
  private readonly expensesApi = inject(ExpensesApi);
  private readonly sharing = inject(Sharing);
  private readonly photosApi = inject(PhotosApi);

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

  protected openSummary(group: Group): void {
    this.dialog.open(SummaryDialog, { data: group, autoFocus: false, maxWidth: '95vw' });
  }

  /** Downloads (or, in the app, shares) the group's expenses as a spreadsheet. */
  protected exportCsv(group: Group): void {
    this.expensesApi.list(group.id).subscribe({
      next: async (expenses) => {
        const csv = expensesCsv(expenses, group.members, {
          locale: this.language.locale(),
          currency: group.currency ?? '',
          t: (key, params) => this.language.translate(key, params),
          formerMember: this.language.translate('expenses.formerMember'),
        });
        try {
          await this.sharing.saveFile(
            new Blob([csv], { type: 'text/csv;charset=utf-8' }),
            csvFileName(group.name, todayIso()),
          );
          this.notify('group.exported');
        } catch (error) {
          this.showError(error);
        }
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  /** A new cover photo, shrunk first. Manager only. */
  protected pickCover(group: Group, input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    from(shrinkImage(file))
      .pipe(switchMap((photo) => this.photosApi.setGroup(group.id, photo)))
      .subscribe({
        next: () => {
          this.group.reload();
          this.notify('group.coverSaved');
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  protected removeCover(group: Group): void {
    this.photosApi.removeGroup(group.id).subscribe({
      next: () => {
        this.group.reload();
        this.notify('group.coverRemoved');
      },
      error: (error: unknown) => this.showError(error),
    });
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
