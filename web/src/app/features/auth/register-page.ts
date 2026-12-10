import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey, fieldErrors } from '../../core/http/problem-details';
import { TranslocoPipe } from '@jsverse/transloco';

/** Mirrors the API's password rule so users get feedback before submitting. The API stays the authority. */
export const STRONG_PASSWORD = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,128}$/;

@Component({
  selector: 'app-register-page',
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
  templateUrl: './register-page.html',
  styleUrl: './auth-page.scss',
})
export class RegisterPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Pre-filled from an invitation link (?email=...). */
  readonly email = input<string>('');

  protected readonly submitting = signal(false);
  /** Translation key of the error to show, so it follows language changes. */
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.pattern(STRONG_PASSWORD)]],
  });

  ngOnInit(): void {
    if (this.email()) {
      this.form.controls.email.setValue(this.email());
    }
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.register(this.form.getRawValue()).subscribe({
      next: ({ email }) => void this.router.navigate(['/verify-email'], { queryParams: { email } }),
      error: (error: unknown) => {
        // Mark the fields the API rejected when we can, otherwise show one message.
        const fields = fieldErrors(error);
        for (const field of fields) {
          this.form.get(field)?.setErrors({ server: true });
        }
        this.error.set(
          fields.length > 0
            ? null
            : errorKey(error, { 409: 'auth.register.emailTaken', 503: 'auth.code.notSent' }),
        );
        this.submitting.set(false);
      },
    });
  }
}
