import { Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { GroupsApi } from '../../core/api/groups-api';
import { errorKey } from '../../core/http/problem-details';
import { DEFAULT_CURRENCY, currencyOptions } from '../../core/i18n/currencies';
import { LanguageService } from '../../core/i18n/language';

/** Lists the user's groups and creates new ones. */
@Component({
  selector: 'app-groups-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    TranslocoPipe,
  ],
  templateUrl: './groups-page.html',
  styleUrl: './groups-page.scss',
})
export class GroupsPage {
  private readonly groupsApi = inject(GroupsApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);

  /** Loading, error and data states come from one resource instead of three hand-managed flags. */
  protected readonly groups = rxResource({ stream: () => this.groupsApi.listMine() });

  protected readonly creating = signal(false);
  /** Translation key of the error to show, so it follows language changes. */
  protected readonly createError = signal<string | null>(null);
  // Wrapped in a FormGroup so the <form> gets the [formGroup] directive, which is what emits (ngSubmit).
  protected readonly form = new FormGroup({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100), Validators.pattern(/\S/)],
    }),
    currency: new FormControl(DEFAULT_CURRENCY, { nonNullable: true }),
  });
  protected readonly newGroupName = this.form.controls.name;

  protected readonly errorKey = errorKey;
  protected readonly currencyOptions = computed(() => currencyOptions(this.language.locale()));

  protected create(): void {
    if (this.newGroupName.invalid) {
      this.newGroupName.markAsTouched();
      return;
    }

    this.creating.set(true);
    this.createError.set(null);

    this.groupsApi
      .create(this.newGroupName.value.trim(), this.form.controls.currency.value)
      .subscribe({
        next: (group) => void this.router.navigate(['/groups', group.id]),
        error: (error: unknown) => {
          this.createError.set(errorKey(error));
          this.creating.set(false);
        },
      });
  }
}
