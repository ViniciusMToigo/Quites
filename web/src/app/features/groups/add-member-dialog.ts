import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslocoPipe } from '@jsverse/transloco';

/** Who to add: the e-mail, and a name used only if they don't have an account yet. */
export interface AddMemberResult {
  email: string;
  name?: string;
}

/** Asks for the e-mail of the person to add. People without an account get an invitation. */
@Component({
  selector: 'app-add-member-dialog',
  imports: [
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    TranslocoPipe,
  ],
  template: `
    <h2 mat-dialog-title>{{ 'members.addTitle' | transloco }}</h2>
    <form [formGroup]="form" (ngSubmit)="save()" novalidate>
      <mat-dialog-content>
        <div class="fields">
          <mat-form-field>
            <mat-label>{{ 'common.emailLabel' | transloco }}</mat-label>
            <input
              matInput
              type="email"
              formControlName="email"
              autocomplete="off"
              cdkFocusInitial
            />
            @if (form.controls.email.hasError('required')) {
              <mat-error>{{ 'auth.emailRequired' | transloco }}</mat-error>
            } @else if (form.controls.email.hasError('email')) {
              <mat-error>{{ 'common.invalidEmail' | transloco }}</mat-error>
            }
          </mat-form-field>
          <mat-form-field subscriptSizing="dynamic">
            <mat-label>{{ 'members.nameLabel' | transloco }}</mat-label>
            <input matInput formControlName="name" maxlength="100" />
            <mat-hint>{{ 'members.nameHint' | transloco }}</mat-hint>
          </mat-form-field>
        </div>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button mat-button type="button" mat-dialog-close>{{ 'common.cancel' | transloco }}</button>
        <button mat-flat-button type="submit">{{ 'members.add' | transloco }}</button>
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
  `,
})
export class AddMemberDialog {
  private readonly dialogRef = inject(MatDialogRef<AddMemberDialog, AddMemberResult>);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    name: ['', Validators.maxLength(100)],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { email, name } = this.form.getRawValue();
    this.dialogRef.close({ email: email.trim(), name: name.trim() || undefined });
  }
}
