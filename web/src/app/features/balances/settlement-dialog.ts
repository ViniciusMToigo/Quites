import { formatNumber } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { currencyDigits, currencySymbol } from '../../core/i18n/currencies';
import { LanguageService } from '../../core/i18n/language';
import { SettlementRequest, User } from '../../core/models/api.models';
import { maxDecimals } from '../../shared/money-validators';
import { todayIso } from '../expenses/expense-dialog';

export interface SettlementDialogData {
  members: User[];
  /** The group's currency (ISO code). */
  currency: string;
  /** Pre-filled from a suggested payment; the user can still change everything. */
  fromUserId: string;
  toUserId: string;
  amount?: number;
}

/** Same limit as the API. */
const MAX_AMOUNT = 1_000_000;

/** Records "who paid whom". Closes with the SettlementRequest to send, or nothing if cancelled. */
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
              @for (member of data.members; track member.id) {
                <mat-option [value]="member.id">{{ member.name }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <mat-form-field>
            <mat-label>{{ 'balances.dialog.to' | transloco }}</mat-label>
            <mat-select formControlName="toUserId">
              @for (member of data.members; track member.id) {
                <mat-option [value]="member.id">{{ member.name }}</mat-option>
              }
            </mat-select>
            @if (form.hasError('samePerson')) {
              <mat-hint class="hint-error">{{ 'balances.dialog.samePerson' | transloco }}</mat-hint>
            }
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
              @if (form.controls.amount.hasError('required')) {
                <mat-error>{{ 'expenses.dialog.amountRequired' | transloco }}</mat-error>
              } @else if (form.controls.amount.hasError('min')) {
                <mat-error>{{ 'expenses.dialog.amountMin' | transloco }}</mat-error>
              } @else if (form.controls.amount.hasError('max')) {
                <mat-error>
                  {{ 'expenses.dialog.amountMax' | transloco: { max: maxAmountText() } }}
                </mat-error>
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
    .hint-error {
      color: var(--mat-sys-error);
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
  protected readonly maxAmountText = computed(() =>
    formatNumber(MAX_AMOUNT, this.language.locale()),
  );

  protected readonly form = inject(FormBuilder).group(
    {
      fromUserId: [this.data.fromUserId, Validators.required],
      toUserId: [this.data.toUserId, Validators.required],
      amount: [
        this.data.amount ?? (null as number | null),
        [
          Validators.required,
          Validators.min(this.digits === 0 ? 1 : 0.01),
          Validators.max(MAX_AMOUNT),
          maxDecimals(this.digits),
        ],
      ],
      date: [todayIso(), Validators.required],
    },
    { validators: differentPeople },
  );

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

function differentPeople(group: AbstractControl): ValidationErrors | null {
  const { fromUserId, toUserId } = group.value as { fromUserId: string; toUserId: string };
  return fromUserId && fromUserId === toUserId ? { samePerson: true } : null;
}
