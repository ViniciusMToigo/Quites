import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, output } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable, filter, switchMap } from 'rxjs';
import { ExpensesApi } from '../../core/api/expenses-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { MoneyPipe } from '../../core/i18n/money.pipe';
import { Expense, ExpenseRequest, Group } from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { ExpenseDialog, ExpenseDialogData } from './expense-dialog';

/** The group's expenses: list, add, edit and delete. */
@Component({
  selector: 'app-expenses-panel',
  imports: [
    DatePipe,
    MoneyPipe,
    TranslocoPipe,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatTooltipModule,
  ],
  templateUrl: './expenses-panel.html',
  styleUrl: './expenses-panel.scss',
})
export class ExpensesPanel {
  private readonly expensesApi = inject(ExpensesApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly language = inject(LanguageService);

  readonly group = input.required<Group>();
  /** Asks the page to open the currency picker (expenses need the group's currency first). */
  readonly chooseCurrency = output<void>();

  protected readonly isManager = computed(
    () => this.group().ownerUserId === this.auth.currentUser()?.id,
  );

  protected readonly expenses = rxResource({
    params: () => this.group().id,
    stream: ({ params: groupId }) => this.expensesApi.list(groupId),
  });

  /** The group's balances, to show how much the current user is owed or owes. */
  protected readonly balances = rxResource({
    params: () => (this.group().currency ? this.group().id : undefined),
    stream: ({ params: groupId }) => this.expensesApi.balances(groupId),
  });

  /** Positive: the current user gets money back. Negative: they owe. Null while loading. */
  protected readonly myBalance = computed(() => {
    if (!this.balances.hasValue()) {
      return null;
    }
    const me = this.auth.currentUser()?.id;
    return this.balances.value().balances.find((b) => b.userId === me)?.amount ?? 0;
  });

  private readonly memberNames = computed(
    () => new Map(this.group().members.map((member) => [member.id, member.name])),
  );

  protected readonly errorKey = errorKey;

  protected payerName(expense: Expense): string {
    return (
      this.memberNames().get(expense.paidByUserId) ??
      this.language.translate('expenses.formerMember')
    );
  }

  /**
   * What this expense means for the current user: positive if they paid and get money back,
   * negative if someone else paid their part, zero if it evens out, null if they're not in it.
   */
  protected myNet(expense: Expense): number | null {
    const me = this.auth.currentUser()?.id;
    const share = expense.shares.find((s) => s.userId === me)?.amount;
    if (expense.paidByUserId === me) {
      // Rounded to cents: 100.3 - 50.15 is 50.149999… in floating point.
      return Math.round((expense.amount - (share ?? 0)) * 100) / 100;
    }
    return share === undefined ? null : -share;
  }

  /**
   * How the expense was split, when it isn't simply "equally among everyone": a translation key and
   * its parameters, or null.
   */
  protected splitLabel(expense: Expense): { key: string; count?: number } | null {
    switch (expense.splitMethod) {
      case 'Exact':
        return { key: 'expenses.splitBy.Exact' };
      case 'Percentage':
        return { key: 'expenses.splitBy.Percentage' };
      case 'Shares':
        return { key: 'expenses.splitBy.Shares' };
    }
    const everyone = this.group().members.every((member) =>
      expense.shares.some((share) => share.userId === member.id),
    );
    return everyone ? null : { key: 'expenses.splitBy.Some', count: expense.shares.length };
  }

  protected add(): void {
    if (!this.group().currency) {
      return;
    }
    this.openDialog(
      undefined,
      (request) => this.expensesApi.create(this.group().id, request),
      'expenses.added',
    );
  }

  protected edit(expense: Expense): void {
    this.openDialog(
      expense,
      (request) => this.expensesApi.update(expense.id, request),
      'expenses.updated',
    );
  }

  protected remove(expense: Expense): void {
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data: {
          title: this.language.translate('expenses.deleteTitle'),
          message: this.language.translate('expenses.deleteMessage', {
            description: expense.description,
          }),
        },
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.expensesApi.delete(expense.id)),
      )
      .subscribe({
        next: () => this.done('expenses.deleted'),
        error: (error: unknown) => this.showError(error),
      });
  }

  private openDialog(
    expense: Expense | undefined,
    send: (request: ExpenseRequest) => Observable<Expense>,
    successKey: string,
  ): void {
    const data: ExpenseDialogData = {
      members: this.group().members,
      currency: this.group().currency!,
      expense,
      defaultPayerId: this.auth.currentUser()?.id ?? this.group().members[0].id,
    };

    this.dialog
      .open<ExpenseDialog, ExpenseDialogData, ExpenseRequest>(ExpenseDialog, { data })
      .afterClosed()
      .pipe(
        // Cancel closes with '' (mat-dialog-close has no value) and Escape with undefined: only a real request goes on.
        filter(
          (request): request is ExpenseRequest => typeof request === 'object' && request !== null,
        ),
        switchMap(send),
      )
      .subscribe({
        next: () => this.done(successKey),
        error: (error: unknown) => this.showError(error),
      });
  }

  private done(key: string): void {
    this.expenses.reload();
    this.balances.reload();
    this.snackBar.open(this.language.translate(key), undefined, { duration: 3000 });
  }

  private showError(error: unknown): void {
    this.snackBar.open(
      this.language.translate(errorKey(error)),
      this.language.translate('common.dismiss'),
    );
  }
}
