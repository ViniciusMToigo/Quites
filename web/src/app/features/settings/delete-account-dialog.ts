import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey, fieldErrors } from '../../core/http/problem-details';

/**
 * Explains what deleting the account does and asks for the password to confirm. Closes with true once
 * the account is deleted (the session has ended by then).
 */
@Component({
  selector: 'app-delete-account-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'settings.deleteAccount.title' | transloco }}</h2>
    <form (submit)="$event.preventDefault(); remove()" novalidate>
      <mat-dialog-content>
        <p class="message">{{ 'settings.deleteAccount.message' | transloco }}</p>
        <mat-form-field class="password">
          <mat-label>{{ 'settings.deleteAccount.passwordLabel' | transloco }}</mat-label>
          <input
            matInput
            type="password"
            [formControl]="password"
            autocomplete="current-password"
            cdkFocusInitial
          />
          @if (password.hasError('required')) {
            <mat-error>{{ 'auth.passwordRequired' | transloco }}</mat-error>
          } @else if (password.hasError('wrong')) {
            <mat-error>{{ 'settings.deleteAccount.wrongPassword' | transloco }}</mat-error>
          }
        </mat-form-field>
        @if (error(); as key) {
          <p class="form-error" role="alert">{{ key | transloco }}</p>
        }
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | transloco }}</button>
        <button mat-flat-button type="submit" class="danger" [disabled]="deleting()">
          {{ 'settings.deleteAccount.button' | transloco }}
        </button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .message {
      max-width: 420px;
      margin-top: 0;
    }
    .password {
      width: 100%;
    }
    .form-error {
      margin: 8px 0 0;
      color: var(--mat-sys-error);
    }
    .danger {
      --mat-button-filled-container-color: var(--mat-sys-error);
      --mat-button-filled-label-text-color: var(--mat-sys-on-error);
    }
  `,
})
export class DeleteAccountDialog {
  private readonly auth = inject(AuthService);
  private readonly dialogRef = inject(MatDialogRef<DeleteAccountDialog, boolean>);

  protected readonly deleting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly password = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });

  protected remove(): void {
    if (this.password.invalid) {
      this.password.markAsTouched();
      return;
    }

    this.deleting.set(true);
    this.error.set(null);
    this.auth.deleteAccount(this.password.value).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.deleting.set(false);
        if (fieldErrors(error).includes('password')) {
          this.password.setErrors({ wrong: true });
          this.password.markAsTouched();
        } else {
          this.error.set(errorKey(error));
        }
      },
    });
  }
}
