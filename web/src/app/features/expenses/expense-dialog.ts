import { formatCurrency, formatNumber } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatIconModule } from '@angular/material/icon';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { LanguageService } from '../../core/i18n/language';
import { currencyDigits, currencySymbol } from '../../core/i18n/currencies';
import { maxDecimals } from '../../shared/money-validators';
import { CATEGORIES, categoryIcon, detectCategory } from '../../core/categories/categories';
import {
  Expense,
  ExpenseCategory,
  ExpenseRequest,
  SplitMethod,
  User,
} from '../../core/models/api.models';
import { previewSplit, SplitProblem, SplitRow } from './split';

/** Same limit as the API. */
const MAX_AMOUNT = 1_000_000;

export const SPLIT_METHODS: SplitMethod[] = ['Equal', 'Exact', 'Percentage', 'Shares'];

export interface ExpenseDialogData {
  members: User[];
  /** The group's currency (ISO code): sets the symbol and how many decimals are allowed. */
  currency: string;
  /** Present when editing, absent when adding. */
  expense?: Expense;
  defaultPayerId: string;
}

/** Same limit as the API. */
export const MAX_RECEIPT_BYTES = 5 * 1024 * 1024;

/**
 * What the dialog closes with: the expense to send, and what to do with the receipt once it is saved:
 * a new file to attach, null to remove the current one, undefined to leave it as it is.
 */
export interface ExpenseDialogResult {
  request: ExpenseRequest;
  receipt?: File | null;
}

/** Add/edit form for an expense. Closes with an ExpenseDialogResult, or nothing if cancelled. */
@Component({
  selector: 'app-expense-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    TranslocoPipe,
  ],
  templateUrl: './expense-dialog.html',
  styleUrl: './expense-dialog.scss',
})
export class ExpenseDialog {
  private readonly dialogRef = inject(MatDialogRef<ExpenseDialog, ExpenseDialogResult>);
  protected readonly data = inject<ExpenseDialogData>(MAT_DIALOG_DATA);
  protected readonly isEdit = this.data.expense !== undefined;

  private readonly language = inject(LanguageService);
  protected readonly currencySymbol = computed(() =>
    currencySymbol(this.data.currency, this.language.locale()),
  );
  /** 2 for most currencies, 0 for those without cents (the amount must then be a whole number). */
  protected readonly digits = currencyDigits(this.data.currency);
  protected readonly step = this.digits === 0 ? '1' : '0.01';
  protected readonly maxAmountText = computed(() =>
    formatNumber(MAX_AMOUNT, this.language.locale()),
  );

  protected readonly form = inject(FormBuilder).group({
    description: [
      this.data.expense?.description ?? '',
      [Validators.required, Validators.maxLength(200), Validators.pattern(/\S/)],
    ],
    amount: [
      this.data.expense?.amount ?? (null as number | null),
      [
        Validators.required,
        Validators.min(this.digits === 0 ? 1 : 0.01),
        Validators.max(MAX_AMOUNT),
        maxDecimals(this.digits),
      ],
    ],
    date: [this.data.expense?.date ?? todayIso(), Validators.required],
    paidByUserId: [
      this.data.expense?.paidByUserId ?? this.data.defaultPayerId,
      Validators.required,
    ],
  });

  protected readonly categories = CATEGORIES;
  protected readonly categoryIcon = categoryIcon;
  /**
   * The category picked by hand, or null while the app picks it from the description (it then
   * follows what is typed). An expense saved with a hand-picked category keeps it.
   */
  protected readonly chosenCategory = signal<ExpenseCategory | null>(
    this.data.expense?.category ?? null,
  );
  private readonly description = toSignal(this.form.controls.description.valueChanges, {
    initialValue: this.form.controls.description.value,
  });
  protected readonly category = computed(
    () => this.chosenCategory() ?? detectCategory(this.description() ?? ''),
  );

  /** A new file picked to attach, or null when the current receipt is to be removed. */
  protected readonly newReceipt = signal<File | null | undefined>(undefined);
  protected readonly receiptTooBig = signal(false);
  /** Whether the expense will have a receipt once saved. */
  protected readonly hasReceipt = computed(() => {
    const pick = this.newReceipt();
    return pick === undefined ? !!this.data.expense?.receiptContentType : pick !== null;
  });

  protected pickReceipt(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = ''; // so picking the same file again still fires
    if (!file) {
      return;
    }
    // Photos are shrunk before upload, so only a big PDF can really be too big.
    const tooBig = file.type === 'application/pdf' && file.size > MAX_RECEIPT_BYTES;
    this.receiptTooBig.set(tooBig);
    if (!tooBig) {
      this.newReceipt.set(file);
    }
  }

  protected removeReceipt(): void {
    this.receiptTooBig.set(false);
    this.newReceipt.set(this.data.expense?.receiptContentType ? null : undefined);
  }

  protected readonly methods = SPLIT_METHODS;
  protected readonly method = signal<SplitMethod>(this.data.expense?.splitMethod ?? 'Equal');
  protected readonly rows = signal<SplitRow[]>(initialRows(this.data));
  /** Whether the user tried to save: from then on, a split problem shows as an error. */
  protected readonly submitted = signal(false);

  private readonly amount = toSignal(this.form.controls.amount.valueChanges, {
    initialValue: this.form.controls.amount.value,
  });
  protected readonly preview = computed(() =>
    previewSplit(toNumber(this.amount()), this.method(), this.rows(), this.digits),
  );

  private readonly names = new Map(this.data.members.map((member) => [member.id, member.name]));

  protected nameOf(userId: string): string {
    return this.names.get(userId) ?? '';
  }

  protected money(amount: number): string {
    const locale = this.language.locale();
    return formatCurrency(
      amount,
      locale,
      currencySymbol(this.data.currency, locale),
      this.data.currency,
    );
  }

  protected problemText(problem: SplitProblem): string {
    const params = { ...problem.params } as Record<string, string | number>;
    if (problem.params?.['amount'] !== undefined) {
      params['amount'] = this.money(problem.params['amount']);
    }
    if (problem.params?.['value'] !== undefined) {
      params['value'] = formatNumber(problem.params['value'], this.language.locale());
    }
    return this.language.translate(problem.key, params);
  }

  /** Text after a person's input: the currency symbol, "%" or "shares". */
  protected readonly valueUnit = computed(() => {
    switch (this.method()) {
      case 'Exact':
        return this.currencySymbol();
      case 'Percentage':
        return '%';
      default:
        return this.language.translate('expenses.split.sharesUnit');
    }
  });

  /** Switching method keeps who takes part and fills in a sensible starting value for each. */
  protected setMethod(method: SplitMethod): void {
    this.method.set(method);
    // Percentages start even (33.34 / 33.33 / 33.33). Amounts start empty: each one is capped at what
    // is left of the total, so pre-filled amounts would leave no room to type.
    const even = previewSplit(100, 'Equal', this.rows(), 2).amounts;

    this.rows.update((rows) =>
      rows.map((row) => {
        if (!row.included) {
          return { ...row, value: null };
        }
        switch (method) {
          case 'Shares':
            return { ...row, value: 1 };
          case 'Percentage':
            return { ...row, value: even?.get(row.userId) ?? null };
          default:
            return { ...row, value: null };
        }
      }),
    );
  }

  protected toggle(userId: string): void {
    this.rows.update((rows) =>
      rows.map((row) =>
        row.userId !== userId
          ? row
          : {
              ...row,
              included: !row.included,
              value: !row.included && this.method() === 'Shares' ? (row.value ?? 1) : row.value,
            },
      ),
    );
  }

  protected setValue(userId: string, input: HTMLInputElement): void {
    const typed = input.value.trim() === '' ? null : Number(input.value);
    let value = typed !== null && Number.isFinite(typed) ? typed : null;

    // An amount can't go past what is left of the total: it becomes the most it can be.
    const max = this.method() === 'Exact' ? this.amountLeftFor(userId) : null;
    if (value !== null && max !== null && value > max) {
      value = max;
      input.value = String(max);
    }

    this.rows.update((rows) =>
      rows.map((row) => (row.userId === userId ? { ...row, value } : row)),
    );
  }

  /** The total minus what the others taking part already have, or null while the total is invalid. */
  private amountLeftFor(userId: string): number | null {
    const total = toNumber(this.amount());
    if (total === null || total <= 0) {
      return null;
    }
    const units = 10 ** this.digits;
    const others = this.rows()
      .filter((row) => row.included && row.userId !== userId)
      .reduce((sum, row) => sum + Math.round((row.value ?? 0) * units), 0);
    return Math.max(0, Math.round(total * units) - others) / units;
  }

  protected save(): void {
    this.submitted.set(true);
    if (this.form.invalid || this.preview().problem !== null) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const method = this.method();
    this.dialogRef.close({
      request: {
        description: value.description!.trim(),
        amount: Number(value.amount),
        date: value.date!,
        paidByUserId: value.paidByUserId!,
        split: {
          method,
          participants: this.rows()
            .filter((row) => row.included)
            .map((row) =>
              method === 'Equal'
                ? { userId: row.userId }
                : { userId: row.userId, value: row.value! },
            ),
        },
        category: this.chosenCategory(),
      },
      receipt: this.newReceipt(),
    });
  }
}

/** Everyone takes part in a new expense; an existing one shows who took part and what was typed. */
function initialRows(data: ExpenseDialogData): SplitRow[] {
  const shares = data.expense?.shares;
  return data.members.map((member) => {
    const share = shares?.find((s) => s.userId === member.id);
    return {
      userId: member.id,
      included: shares === undefined || share !== undefined,
      value: share?.value ?? null,
    };
  });
}

function toNumber(value: number | string | null | undefined): number | null {
  if (value === null || value === undefined || value === '') {
    return null;
  }
  const number = Number(value);
  return Number.isFinite(number) ? number : null;
}

/** Today's date in the user's time zone, as the API expects it (yyyy-MM-dd). */
export function todayIso(now = new Date()): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
