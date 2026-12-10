import { formatCurrency } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { currencyDigits, currencySymbol } from '../../core/i18n/currencies';
import { LanguageService } from '../../core/i18n/language';
import { MemberBalance, SettlementRequest } from '../../core/models/api.models';
import { maxDecimals } from '../../shared/money-validators';
import { todayIso } from '../expenses/expense-dialog';

export interface SettlementDialogData {
  /** Current balances: only who owes can pay, only who is owed can receive. */
  balances: MemberBalance[];
  /** The group's currency (ISO code). */
  currency: string;
  /** Pre-filled from a suggested payment; the user can still change everything. */
  fromUserId: string;
  toUserId: string;
  amount?: number;
}

/**
 * Records "who paid whom". Only someone who owes can pay, only someone who is owed can receive, and the
 * amount can't be more than what is still owed. Closes with the SettlementRequest, or nothing if cancelled.
 */
@Component({
  selector: 'app-settlement-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'balances.dialog.title' | transloco }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        <div class="fields">
          <mat-form-field>
            <mat-label>{{ 'balances.dialog.from' | transloco }}</mat-label>
            <mat-select formControlName="fromUserId">
              @for (person of payers; track person.userId) {
                <mat-option [value]="person.userId">
                  {{ person.name }} ·
                  {{ 'balances.owes' | transloco: { amount: money(-person.amount) } }}
                </mat-option>
              }
            </mat-select>
          </mat-form-field>

          <mat-form-field>
            <mat-label>{{ 'balances.dialog.to' | transloco }}</mat-label>
            <mat-select formControlName="toUserId">
              @for (person of receivers; track person.userId) {
                <mat-option [value]="person.userId">
                  {{ person.name }} ·
                  {{ 'balances.getsBack' | transloco: { amount: money(person.amount) } }}
                </mat-option>
              }
            </mat-select>
          </mat-form-field>

          <div class="row">
            <mat-form-field>
              <mat-label>
                {{ 'expenses.dialog.amount' | transloco: { symbol: currencySymbol() } }}
              </mat-label>
              <input
                matInput
                type="number"
                inputmode="decimal"
                [min]="step"
                [step]="step"
                formControlName="amount"
                cdkFocusInitial
              />
              @if (maxAmount(); as max) {
                <mat-hint>{{
                  'balances.dialog.upTo' | transloco: { amount: money(max) }
                }}</mat-hint>
              }
              @if (form.controls.amount.hasError('required')) {
                <mat-error>{{ 'expenses.dialog.amountRequired' | transloco }}</mat-error>
              } @else if (form.controls.amount.hasError('min')) {
                <mat-error>{{ 'expenses.dialog.amountMin' | transloco }}</mat-error>
              } @else if (form.controls.amount.hasError('decimals')) {
                <mat-error>
                  {{
                    (digits === 0
                      ? 'expenses.dialog.amountWhole'
                      : 'expenses.dialog.amountDecimals'
                    ) | transloco
                  }}
                </mat-error>
              }
            </mat-form-field>

            <mat-form-field>
              <mat-label>{{ 'expenses.dialog.date' | transloco }}</mat-label>
              <input matInput type="date" formControlName="date" />
              @if (form.controls.date.invalid) {
                <mat-error>{{ 'expenses.dialog.dateRequired' | transloco }}</mat-error>
              }
            </mat-form-field>
          </div>
        </div>
      </mat-dialog-content>

      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | transloco }}</button>
        <button mat-flat-button type="submit">{{ 'balances.dialog.save' | transloco }}</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .fields {
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-width: min(380px, 80vw);
    }
    .row {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
    }
    .row mat-form-field {
      flex: 1;
      min-width: 150px;
    }
  `,
})
export class SettlementDialog {
  private readonly dialogRef = inject(MatDialogRef<SettlementDialog, SettlementRequest>);
  private readonly language = inject(LanguageService);
  protected readonly data = inject<SettlementDialogData>(MAT_DIALOG_DATA);

  protected readonly currencySymbol = computed(() =>
    currencySymbol(this.data.currency, this.language.locale()),
  );
  protected readonly digits = currencyDigits(this.data.currency);
  protected readonly step = this.digits === 0 ? '1' : '0.01';
  protected readonly payers = this.data.balances.filter((b) => b.amount < 0);
  protected readonly receivers = this.data.balances.filter((b) => b.amount > 0);

  protected readonly form = inject(FormBuilder).group({
    fromUserId: [pick(this.payers, this.data.fromUserId), Validators.required],
    toUserId: [pick(this.receivers, this.data.toUserId), Validators.required],
    amount: [
      this.data.amount ?? (null as number | null),
      [Validators.required, Validators.min(this.digits === 0 ? 1 : 0.01), maxDecimals(this.digits)],
    ],
    date: [todayIso(), Validators.required],
  });

  private readonly people = toSignal(this.form.valueChanges, { initialValue: this.form.value });

  /** What is still owed between the two: the most the payment can be. */
  protected readonly maxAmount = computed(() => {
    const { fromUserId, toUserId } = this.people();
    const owes = -(this.payers.find((b) => b.userId === fromUserId)?.amount ?? 0);
    const owed = this.receivers.find((b) => b.userId === toUserId)?.amount ?? 0;
    return owes > 0 && owed > 0 ? Math.min(owes, owed) : null;
  });

  constructor() {
    // Typing more than is owed, or picking people who owe less, brings the amount down to the limit.
    this.form.valueChanges.subscribe(() => this.capAmount());
  }

  /** An amount over what is still owed becomes the most it can be. */
  private capAmount(): void {
    const max = this.maxAmount();
    const amount = this.form.controls.amount.value;
    if (max !== null && amount !== null && Number(amount) > max) {
      this.form.controls.amount.setValue(max);
    }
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

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.dialogRef.close({
      fromUserId: value.fromUserId!,
      toUserId: value.toUserId!,
      amount: Number(value.amount),
      date: value.date!,
    });
  }
}

/** The pre-filled person if they can take part, otherwise the first one who can. */
function pick(people: MemberBalance[], preferred: string): string | null {
  return people.some((p) => p.userId === preferred) ? preferred : (people[0]?.userId ?? null);
}
