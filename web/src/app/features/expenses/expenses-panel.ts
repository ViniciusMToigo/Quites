import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable, catchError, filter, from, of, switchMap, map } from 'rxjs';
import { ExpensesApi } from '../../core/api/expenses-api';
import { AuthService } from '../../core/auth/auth.service';
import { CATEGORIES, categoryIcon, categoryOf } from '../../core/categories/categories';
import { shrinkImage } from '../../core/files/shrink-image';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { MoneyPipe } from '../../core/i18n/money.pipe';
import { Expense, ExpenseCategory, ExpenseRequest, Group } from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { BalancesDialog } from '../balances/balances-dialog';
import { ExpenseDialog, ExpenseDialogData, ExpenseDialogResult } from './expense-dialog';
import { ReceiptDialog } from './receipt-dialog';
import { Notifier } from '../../shared/notifier';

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
    MatFormFieldModule,
    MatSelectModule,
  ],
  templateUrl: './expenses-panel.html',
  styleUrl: './expenses-panel.scss',
})
export class ExpensesPanel {
  private readonly expensesApi = inject(ExpensesApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly money = new MoneyPipe();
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

  protected readonly me = computed(() => this.auth.currentUser()?.id);

  protected readonly categories = CATEGORIES;
  /** Text typed in the search box: matches the description, the category name or who paid. */
  protected readonly query = signal('');
  protected readonly categoryFilter = signal<ExpenseCategory | null>(null);
  /** Expenses this person paid or takes part in. */
  protected readonly personFilter = signal<string | null>(null);
  protected readonly showFilters = signal(false);

  protected readonly filtering = computed(
    () => !!this.query().trim() || this.categoryFilter() !== null || this.personFilter() !== null,
  );

  /** The expenses that match the search and filters (all of them without any). */
  protected readonly filtered = computed(() => {
    const all = this.expenses.hasValue() ? this.expenses.value() : [];
    const words = plainText(this.query()).split(' ').filter(Boolean);
    const category = this.categoryFilter();
    const person = this.personFilter();
    return all.filter((expense) => {
      const kind = categoryOf(expense);
      if (category && kind !== category) return false;
      if (
        person &&
        expense.paidByUserId !== person &&
        !expense.shares.some((share) => share.userId === person)
      ) {
        return false;
      }
      if (words.length === 0) return true;
      const text = plainText(
        [
          expense.description,
          this.language.translate(`categories.${kind}`),
          this.nameOf(expense.paidByUserId),
        ].join(' '),
      );
      return words.every((word) => text.includes(word));
    });
  });

  protected readonly filteredTotal = computed(() =>
    this.filtered().reduce((sum, expense) => sum + expense.amount, 0),
  );

  protected clearFilters(): void {
    this.query.set('');
    this.categoryFilter.set(null);
    this.personFilter.set(null);
  }

  /** The expenses shown (already newest first) in one section per month. */
  protected readonly months = computed(() => {
    const months: { key: string; date: string; expenses: Expense[] }[] = [];
    for (const expense of this.filtered()) {
      const key = expense.date.slice(0, 7); // yyyy-MM
      if (months.at(-1)?.key !== key) {
        months.push({ key, date: `${key}-01`, expenses: [] });
      }
      months.at(-1)!.expenses.push(expense);
    }
    return months;
  });

  /** Ids of the expenses opened to show their details. */
  private readonly expanded = signal<ReadonlySet<string>>(new Set());

  protected isExpanded(expense: Expense): boolean {
    return this.expanded().has(expense.id);
  }

  protected toggle(expense: Expense): void {
    this.expanded.update((open) => {
      const next = new Set(open);
      if (!next.delete(expense.id)) {
        next.add(expense.id);
      }
      return next;
    });
  }

  /** "You" for the current user, the member's name, or "Former member". */
  protected nameOf(userId: string): string {
    if (userId === this.me()) {
      return this.language.translate('expenses.you');
    }
    return this.memberNames().get(userId) ?? this.language.translate('expenses.formerMember');
  }

  /** "Bob paid R$ 300.00", or "You paid R$ 300.00". */
  protected paidLine(expense: Expense, amount: string): string {
    return expense.paidByUserId === this.me()
      ? this.language.translate('expenses.youPaid', { amount })
      : this.language.translate('expenses.paid', {
          name: this.nameOf(expense.paidByUserId),
          amount,
        });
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
   * What the expense means for each person: the payer gets back what the others owe (positive), each
   * of the others owes their part (negative). The payer comes first.
   */
  protected parts(expense: Expense): { userId: string; net: number }[] {
    const own = expense.shares.find((s) => s.userId === expense.paidByUserId)?.amount ?? 0;
    const payer = {
      userId: expense.paidByUserId,
      net: Math.round((expense.amount - own) * 100) / 100,
    };
    const others = expense.shares
      .filter((s) => s.userId !== expense.paidByUserId)
      .map((s) => ({ userId: s.userId, net: -s.amount }));
    return [payer, ...others];
  }

  /** "gets back R$ 45,00" / "owes R$ 45,00", or "you get back…" for the current user (English needs it). */
  protected partLabel(part: { userId: string; net: number }): string {
    const amount = this.money.transform(Math.abs(part.net), this.group().currency);
    const you = part.userId === this.me() ? 'You' : '';
    const key = part.net > 0 ? `getsBack${you}` : part.net < 0 ? `owes${you}` : 'even';
    return this.language.translate(`expenses.part.${key}`, { amount });
  }

  /** The balances and payments of the group. Paying someone changes the balance shown here. */
  protected openBalances(): void {
    this.dialog
      .open(BalancesDialog, { data: this.group(), autoFocus: false, maxWidth: '95vw' })
      .afterClosed()
      .subscribe(() => this.balances.reload());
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

  protected readonly categoryIcon = (expense: Expense) => categoryIcon(categoryOf(expense));
  protected readonly categoryOf = categoryOf;

  protected viewReceipt(expense: Expense): void {
    this.dialog.open(ReceiptDialog, { data: expense, autoFocus: false, maxWidth: '95vw' });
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
      .open<ExpenseDialog, ExpenseDialogData, ExpenseDialogResult>(ExpenseDialog, { data })
      .afterClosed()
      .pipe(
        // Cancel closes with '' (mat-dialog-close has no value) and Escape with undefined: only a real result goes on.
        filter(
          (result): result is ExpenseDialogResult => typeof result === 'object' && result !== null,
        ),
        switchMap((result) =>
          send(result.request).pipe(
            // Then the receipt, which needs the expense's id. If only that fails, the expense is
            // still saved: say so rather than reporting the whole thing as failed.
            switchMap((saved) => this.saveReceipt(saved, result.receipt)),
          ),
        ),
      )
      .subscribe({
        next: (receiptSaved) => {
          this.done(successKey);
          if (!receiptSaved) {
            this.notifier.error(this.language.translate('expenses.receiptFailed'));
          }
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  /** Attaches (photos shrunk first) or removes the receipt. Emits whether that worked. */
  private saveReceipt(expense: Expense, receipt: File | null | undefined): Observable<boolean> {
    if (receipt === undefined) {
      return of(true);
    }
    const request =
      receipt === null
        ? this.expensesApi.removeReceipt(expense.id)
        : from(shrinkImage(receipt)).pipe(
            switchMap((file) =>
              this.expensesApi.attachReceipt(expense.id, file, receipt.name || 'receipt'),
            ),
          );
    return request.pipe(
      map(() => true),
      catchError(() => of(false)),
    );
  }

  private done(key: string): void {
    this.expenses.reload();
    this.balances.reload();
    this.notifier.success(this.language.translate(key));
  }

  private showError(error: unknown): void {
    this.notifier.error(this.language.translate(errorKey(error)));
  }
}

/** Lower case, no accents, single spaces: "Jantar à beira-mar" matches "jantar a beira mar". */
function plainText(text: string): string {
  return text
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, ' ')
    .trim();
}
