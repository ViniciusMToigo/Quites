import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { AuthService, isEmailNotConfirmed } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { TranslocoPipe } from '@jsverse/transloco';

import { InstallCard } from '../../shared/install-card';

@Component({
  selector: 'app-login-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    TranslocoPipe,
    InstallCard,
  ],
  templateUrl: './login-page.html',
  styleUrl: './auth-page.scss',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Bound from the query string (?returnUrl=...) by withComponentInputBinding. */
  readonly returnUrl = input<string>();

  protected readonly submitting = signal(false);
  /** Translation key of the error to show, so it follows language changes. */
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  /** Logs straight into a private copy of the demo data: no form, no password. */
  protected tryDemo(): void {
    this.submitting.set(true);
    this.error.set(null);

    this.auth.startDemo().subscribe({
      next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
      error: (error: unknown) => {
        this.error.set(errorKey(error));
        this.submitting.set(false);
      },
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
      error: (error: unknown) => {
        if (isEmailNotConfirmed(error)) {
          // The API just sent a new code: go type it.
          void this.router.navigate(['/verify-email'], {
            queryParams: { email: this.form.controls.email.value.trim() },
          });
          return;
        }
        this.error.set(errorKey(error, { 401: 'auth.login.invalidCredentials' }));
        this.submitting.set(false);
      },
    });
  }
}

/** Only follow in-app paths, so a crafted link can't redirect the user to another site. */
export function safeReturnUrl(url: string | undefined): string {
  return url && url.startsWith('/') && !url.startsWith('//') ? url : '/groups';
}
