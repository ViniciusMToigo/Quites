import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { TranslocoPipe } from '@jsverse/transloco';
import { ExpensesApi } from '../../core/api/expenses-api';
import { AuthService } from '../../core/auth/auth.service';
import { categoryIcon, categoryOf } from '../../core/categories/categories';
import { errorKey } from '../../core/http/problem-details';
import { MoneyPipe } from '../../core/i18n/money.pipe';
import { Expense, ExpenseCategory, Group } from '../../core/models/api.models';

export interface CategoryTotal {
  category: ExpenseCategory;
  total: number;
  /** Share of the whole, 0 to 100. */
  percent: number;
}

/**
 * Totals per category, biggest first: of the whole group (each expense's amount), or of the user's
 * own part (their share of each expense).
 */
export function totalsByCategory(expenses: Expense[], userId: string | null): CategoryTotal[] {
  const totals = new Map<ExpenseCategory, number>();
  for (const expense of expenses) {
    const amount =
      userId === null
        ? expense.amount
        : (expense.shares.find((share) => share.userId === userId)?.amount ?? 0);
    if (amount > 0) {
      const category = categoryOf(expense);
      totals.set(category, (totals.get(category) ?? 0) + amount);
    }
  }

  const sum = [...totals.values()].reduce((a, b) => a + b, 0);
  return [...totals.entries()]
    .map(([category, total]) => ({
      category,
      total: Math.round(total * 100) / 100,
      percent: sum === 0 ? 0 : (total / sum) * 100,
    }))
    .sort((a, b) => b.total - a.total);
}

/** Where the group's money went, by category, for the group or just for the user. */
@Component({
  selector: 'app-summary-dialog',
  imports: [
    MatDialogModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatIconModule,
    MatProgressBarModule,
    MoneyPipe,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'summary.title' | transloco }}</h2>
    <mat-dialog-content>
      <mat-button-toggle-group
        class="scope"
        [value]="mine()"
        (change)="mine.set($event.value)"
        [hideSingleSelectionIndicator]="true"
      >
        <mat-button-toggle [value]="false">{{
          'summary.groupTotal' | transloco
        }}</mat-button-toggle>
        <mat-button-toggle [value]="true">{{ 'summary.yourShare' | transloco }}</mat-button-toggle>
      </mat-button-toggle-group>

      @if (expenses.isLoading()) {
        <mat-progress-bar mode="indeterminate" />
      } @else if (expenses.error()) {
        <p class="error" role="alert">{{ errorKey(expenses.error()) | transloco }}</p>
      } @else if (totals().length === 0) {
        <p class="empty">{{ 'summary.empty' | transloco }}</p>
      } @else {
        <p class="sum">{{ sum() | money: group.currency }}</p>
        <ul class="totals">
          @for (row of totals(); track row.category) {
            <li>
              <span class="icon" aria-hidden="true">
                <mat-icon>{{ icon(row.category) }}</mat-icon>
              </span>
              <span class="name">{{ 'categories.' + row.category | transloco }}</span>
              <span class="amount">{{ row.total | money: group.currency }}</span>
              <span class="bar" aria-hidden="true">
                <span [style.width.%]="row.percent"></span>
              </span>
              <span class="percent">{{ row.percent.toFixed(0) }}%</span>
            </li>
          }
        </ul>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>{{ 'common.close' | transloco }}</button>
    </mat-dialog-actions>
  `,
  styles: `
    mat-dialog-content {
      min-width: min(420px, 80vw);
    }
    .scope {
      margin-bottom: 12px;
    }
    .sum {
      margin: 0 0 8px;
      font: var(--mat-sys-headline-small);
    }
    .totals {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    li {
      display: grid;
      grid-template-columns: 36px 1fr 7.5rem;
      grid-template-areas:
        'icon name amount'
        'icon bar percent';
      align-items: center;
      column-gap: 12px;
      padding: 8px 0;
    }
    .icon {
      grid-area: icon;
      display: grid;
      place-items: center;
      width: 36px;
      height: 36px;
      border-radius: 50%;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
    .name {
      grid-area: name;
    }
    .amount {
      grid-area: amount;
      text-align: right;
      font: var(--mat-sys-title-small);
    }
    .bar {
      grid-area: bar;
      height: 6px;
      border-radius: 3px;
      background: var(--mat-sys-surface-container-highest);
      overflow: hidden;

      span {
        display: block;
        height: 100%;
        background: var(--mat-sys-primary);
      }
    }
    .percent {
      grid-area: percent;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
      text-align: right;
    }
    .error {
      color: var(--mat-sys-error);
    }
  `,
})
export class SummaryDialog {
  protected readonly group = inject<Group>(MAT_DIALOG_DATA);
  private readonly me = inject(AuthService).currentUser()?.id ?? null;
  private readonly expensesApi = inject(ExpensesApi);

  protected readonly errorKey = errorKey;
  protected readonly icon = categoryIcon;
  /** false: the whole group's spending; true: only the user's part. */
  protected readonly mine = signal(false);

  protected readonly expenses = rxResource({
    params: () => this.group.id,
    stream: ({ params: groupId }) => this.expensesApi.list(groupId),
  });

  protected readonly totals = computed(() =>
    this.expenses.hasValue()
      ? totalsByCategory(this.expenses.value(), this.mine() ? this.me : null)
      : [],
  );

  protected readonly sum = computed(() =>
    this.totals().reduce((total, row) => total + row.total, 0),
  );
}
