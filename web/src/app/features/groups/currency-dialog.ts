import { Component, computed, inject } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { DEFAULT_CURRENCY, currencyOptions } from '../../core/i18n/currencies';
import { LanguageService } from '../../core/i18n/language';

export interface CurrencyDialogData {
  /** The current currency, or null if none was chosen yet. */
  currency: string | null;
}

/** Picks a group's currency. Closes with the chosen ISO code, or nothing if cancelled. */
@Component({
  selector: 'app-currency-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatSelectModule,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'group.currencyTitle' | transloco }}</h2>
    <mat-dialog-content>
      <mat-form-field class="full-width" subscriptSizing="dynamic">
        <mat-label>{{ 'groups.currencyLabel' | transloco }}</mat-label>
        <mat-select [formControl]="currency">
          @for (option of options(); track option.code) {
            <mat-option [value]="option.code">{{ option.label }}</mat-option>
          }
        </mat-select>
        <mat-hint>{{ 'group.currencyHint' | transloco }}</mat-hint>
      </mat-form-field>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | transloco }}</button>
      <button mat-flat-button type="button" (click)="save()">
        {{ 'common.save' | transloco }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .full-width {
      width: 100%;
      min-width: 260px;
    }
  `,
})
export class CurrencyDialog {
  private readonly dialogRef = inject(MatDialogRef<CurrencyDialog, string>);
  private readonly language = inject(LanguageService);
  protected readonly currency = new FormControl(
    inject<CurrencyDialogData>(MAT_DIALOG_DATA).currency ?? DEFAULT_CURRENCY,
    {
      nonNullable: true,
    },
  );
  protected readonly options = computed(() => currencyOptions(this.language.locale()));

  protected save(): void {
    this.dialogRef.close(this.currency.value);
  }
}
