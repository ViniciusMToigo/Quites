import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey, fieldErrors } from '../../core/http/problem-details';
import { STRONG_PASSWORD } from '../auth/register-page';

/** Changes the password, asking for the current one. Closes with true once changed. */
@Component({
  selector: 'app-change-password-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'settings.changePassword' | transloco }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        <div class="fields">
          <mat-form-field>
            <mat-label>{{ 'settings.currentPassword' | transloco }}</mat-label>
            <input
              matInput
              type="password"
              formControlName="current"
              autocomplete="current-password"
              cdkFocusInitial
            />
            @if (form.controls.current.hasError('required')) {
              <mat-error>{{ 'auth.passwordRequired' | transloco }}</mat-error>
            } @else if (form.controls.current.hasError('wrong')) {
              <mat-error>{{ 'settings.wrongPassword' | transloco }}</mat-error>
            }
          </mat-form-field>
          <mat-form-field subscriptSizing="dynamic">
            <mat-label>{{ 'auth.forgot.newPassword' | transloco }}</mat-label>
            <input matInput type="password" formControlName="next" autocomplete="new-password" />
            <mat-hint>{{ 'auth.passwordHint' | transloco }}</mat-hint>
            @if (form.controls.next.hasError('required')) {
              <mat-error>{{ 'auth.passwordRequired' | transloco }}</mat-error>
            } @else if (form.controls.next.hasError('pattern')) {
              <mat-error>{{ 'auth.passwordWeak' | transloco }}</mat-error>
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
          {{ 'settings.changePassword' | transloco }}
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
export class ChangePasswordDialog {
  private readonly auth = inject(AuthService);
  private readonly dialogRef = inject(MatDialogRef<ChangePasswordDialog, boolean>);

  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    current: ['', Validators.required],
    next: ['', [Validators.required, Validators.pattern(STRONG_PASSWORD)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    const { current, next } = this.form.getRawValue();
    this.auth.changePassword(current, next).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        if (fieldErrors(error).includes('currentPassword')) {
          this.form.controls.current.setErrors({ wrong: true });
        } else {
          this.error.set(errorKey(error));
        }
      },
    });
  }
}
