import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { takePendingInvite } from '../join/join-page';
import { ResendCooldown } from './resend-cooldown';
import { Notifier } from '../../shared/notifier';

/** After signing up (or logging in before confirming): type the 6-digit code sent to the e-mail. */
@Component({
  selector: 'app-verify-email-page',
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
  templateUrl: './verify-email-page.html',
  styleUrl: './auth-page.scss',
})
export class VerifyEmailPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notifier = inject(Notifier);
  private readonly language = inject(LanguageService);

  /** Bound from the query string (?email=...) by withComponentInputBinding. */
  readonly email = input<string>('');

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  /** A code was just sent (by the sign-up or the login), so "send again" starts waiting. */
  protected readonly cooldown = new ResendCooldown();

  protected readonly form = inject(FormBuilder).nonNullable.group({
    code: ['', [Validators.required, Validators.pattern(/^\s*\d{6}\s*$/)]],
  });

  ngOnInit(): void {
    if (!this.email()) {
      void this.router.navigate(['/register']);
      return;
    }
    this.cooldown.start();
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.verifyEmail(this.email(), this.form.controls.code.value.trim()).subscribe({
      next: () => {
        // Signed up from an invite link: back to it, to join the group.
        const invite = takePendingInvite();
        void this.router.navigate(invite ? ['/join', invite] : ['/groups']);
      },
      error: (error: unknown) => {
        this.error.set(errorKey(error, { 400: 'auth.code.invalid' }));
        this.submitting.set(false);
      },
    });
  }

  protected resend(): void {
    this.cooldown.start();
    this.auth.resendVerification(this.email()).subscribe({
      next: () => this.notifier.success(this.language.translate('auth.code.sentAgain')),
      error: (error: unknown) => this.error.set(errorKey(error, { 503: 'auth.code.notSent' })),
    });
  }
}
