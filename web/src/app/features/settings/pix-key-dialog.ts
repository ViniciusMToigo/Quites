import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import {
  PIX_KEY_MAX_LENGTH,
  PIX_KEY_TYPES,
  PixKeyType,
  formatPixKey,
  normalizePixKey,
  pixKeyType,
} from '../../core/pix/pix';

/** Sets the user's Pix key: its type, then the key as people write it. Closes with true once saved. */
@Component({
  selector: 'app-pix-key-dialog',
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
    <h2 mat-dialog-title>{{ 'settings.pix.title' | transloco }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        <div class="fields">
          <mat-form-field>
            <mat-label>{{ 'settings.pix.typeLabel' | transloco }}</mat-label>
            <mat-select formControlName="type" (selectionChange)="form.controls.key.reset('')">
              @for (type of types; track type) {
                <mat-option [value]="type">{{
                  'settings.pix.types.' + type | transloco
                }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>{{ 'settings.pix.keyLabel' | transloco }}</mat-label>
            <input
              matInput
              formControlName="key"
              [attr.maxlength]="maxLength"
              [attr.inputmode]="inputMode()"
              [placeholder]="placeholder()"
              autocomplete="off"
              cdkFocusInitial
            />
            @if (form.controls.key.hasError('required')) {
              <mat-error>{{ 'settings.pix.invalid' | transloco }}</mat-error>
            } @else if (form.controls.key.hasError('invalid')) {
              <mat-error>{{ 'settings.pix.invalid' | transloco }}</mat-error>
            }
          </mat-form-field>
          @if (error(); as key) {
            <p class="form-error" role="alert">{{ key | transloco }}</p>
          }
        </div>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | transloco }}</button>
        <button mat-flat-button type="submit" [disabled]="saving()">
          {{ 'common.save' | transloco }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .fields {
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-width: min(360px, 80vw);
    }
    .form-error {
      margin: 8px 0 0;
      color: var(--mat-sys-error);
    }
  `,
})
export class PixKeyDialog {
  private readonly auth = inject(AuthService);
  private readonly dialogRef = inject(MatDialogRef<PixKeyDialog, boolean>);
  private readonly current = inject<string | null>(MAT_DIALOG_DATA, { optional: true });

  protected readonly types = PIX_KEY_TYPES;
  protected readonly maxLength = PIX_KEY_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    type: [(this.current ? pixKeyType(this.current) : 'cpf') as PixKeyType],
    key: [this.current ? formatPixKey(this.current) : '', Validators.required],
  });

  private readonly type = signal(this.form.controls.type.value);

  constructor() {
    this.form.controls.type.valueChanges.subscribe((type) => this.type.set(type));
  }

  protected inputMode(): string {
    const type = this.type();
    return type === 'email'
      ? 'email'
      : type === 'random'
        ? 'text'
        : type === 'phone'
          ? 'tel'
          : 'numeric';
  }

  protected placeholder(): string {
    return {
      cpf: '000.000.000-00',
      cnpj: '00.000.000/0000-00',
      phone: '(11) 98765-4321',
      email: 'nome@exemplo.com',
      random: '123e4567-e89b-12d3-a456-426614174000',
    }[this.type()];
  }

  protected save(): void {
    const { type, key } = this.form.getRawValue();
    const normalized = normalizePixKey(type, key);
    if (!normalized) {
      this.form.controls.key.setErrors(key.trim() ? { invalid: true } : { required: true });
      this.form.controls.key.markAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    this.auth.updatePixKey(normalized).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(errorKey(error));
      },
    });
  }
}
