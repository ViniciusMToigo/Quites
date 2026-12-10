import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey, fieldErrors } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { STRONG_PASSWORD } from './register-page';
import { ResendCooldown } from './resend-cooldown';

/**
 * "Forgot my password", in two steps on one page: the e-mail (a code is sent to it), then the code
 * and the new password. Setting it logs the user in.
 */
@Component({
  selector: 'app-forgot-password-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatProgressBarModule,
    TranslocoPipe,
  ],
  templateUrl: './forgot-password-page.html',
  styleUrl: './auth-page.scss',
})
export class ForgotPasswordPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  private readonly language = inject(LanguageService);

  /** Pre-filled from the login form (?email=...). */
  readonly email = input<string>('');

  protected readonly step = signal<'email' | 'reset'>('email');
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly cooldown = new ResendCooldown();

  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly emailForm = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
  });
  protected readonly resetForm = this.fb.group({
    code: ['', [Validators.required, Validators.pattern(/^\s*\d{6}\s*$/)]],
    password: ['', [Validators.required, Validators.pattern(STRONG_PASSWORD)]],
  });

  ngOnInit(): void {
    this.emailForm.controls.email.setValue(this.email());
  }

  protected sendCode(): void {
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.forgotPassword(this.emailForm.controls.email.value.trim()).subscribe({
      next: () => {
        this.step.set('reset');
        this.cooldown.start();
        this.submitting.set(false);
      },
      error: (error: unknown) => {
        this.error.set(errorKey(error, { 503: 'auth.code.notSent' }));
        this.submitting.set(false);
      },
    });
  }

  protected resend(): void {
    this.cooldown.start();
    this.auth.forgotPassword(this.emailForm.controls.email.value.trim()).subscribe({
      next: () =>
        this.snackBar.open(this.language.translate('auth.code.sentAgain'), undefined, {
          duration: 3000,
        }),
      error: (error: unknown) => this.error.set(errorKey(error, { 503: 'auth.code.notSent' })),
    });
  }

  protected reset(): void {
    if (this.resetForm.invalid) {
      this.resetForm.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const { code, password } = this.resetForm.getRawValue();
    this.auth
      .resetPassword(this.emailForm.controls.email.value.trim(), code.trim(), password)
      .subscribe({
        next: () => {
          this.snackBar.open(this.language.translate('auth.forgot.done'), undefined, {
            duration: 3000,
          });
          void this.router.navigate(['/groups']);
        },
        error: (error: unknown) => {
          const fields = fieldErrors(error);
          this.error.set(
            fields.includes('newPassword')
              ? 'auth.passwordWeak'
              : errorKey(error, { 400: 'auth.code.invalid' }),
          );
          this.submitting.set(false);
        },
      });
  }
}
