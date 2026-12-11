import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter, from, switchMap } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { formatPixKey, pixKeyType } from '../../core/pix/pix';
import { LANGUAGES, LanguageService } from '../../core/i18n/language';
import { THEME_MODES, ThemeService } from '../../core/theme/theme';
import { shrinkImage } from '../../core/files/shrink-image';
import { Avatar } from '../../shared/avatar';
import { InstallCard } from '../../shared/install-card';
import { Notifier } from '../../shared/notifier';
import { ChangePasswordDialog } from './change-password-dialog';
import { DeleteAccountDialog } from './delete-account-dialog';
import { PixKeyDialog } from './pix-key-dialog';

/** The user's account, the app's look and language, and logging out. */

@Component({
  selector: 'app-settings-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatRadioModule,
    TranslocoPipe,
    Avatar,
    InstallCard,
  ],
  templateUrl: './settings-page.html',
  styleUrl: './settings-page.scss',
})
export class SettingsPage {
  protected readonly auth = inject(AuthService);
  protected readonly language = inject(LanguageService);
  protected readonly theme = inject(ThemeService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  private readonly router = inject(Router);

  protected readonly languages = LANGUAGES;
  protected readonly themeModes = THEME_MODES;
  protected readonly savingName = signal(false);
  protected readonly name = new FormControl(this.auth.currentUser()?.name ?? '', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(100), Validators.pattern(/\S/)],
  });

  protected saveName(): void {
    const name = this.name.value.trim();
    if (this.name.invalid || name === this.auth.currentUser()?.name) {
      this.name.markAsTouched();
      return;
    }

    this.savingName.set(true);
    this.auth.updateProfile(name).subscribe({
      next: () => {
        this.savingName.set(false);
        this.name.markAsPristine();
        this.notifier.success(this.language.translate('settings.nameSaved'));
      },
      error: (error: unknown) => {
        this.savingName.set(false);
        this.notifier.error(this.language.translate(errorKey(error)));
      },
    });
  }

  protected changePassword(): void {
    this.dialog
      .open<ChangePasswordDialog, void, boolean>(ChangePasswordDialog)
      .afterClosed()
      .pipe(filter((changed) => changed === true))
      .subscribe(() => this.notifier.success(this.language.translate('settings.passwordChanged')));
  }

  /** A new profile photo, shrunk to 512 px first (it is only ever shown small). */
  protected pickPhoto(input: HTMLInputElement): void {
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    from(shrinkImage(file, 512))
      .pipe(switchMap((photo) => this.auth.updatePhoto(photo)))
      .subscribe({
        next: () => this.notifier.success(this.language.translate('settings.photo.saved')),
        error: (error: unknown) => this.notifier.error(this.language.translate(errorKey(error))),
      });
  }

  protected removePhoto(): void {
    this.auth.removePhoto().subscribe({
      next: () => this.notifier.success(this.language.translate('settings.photo.removed')),
      error: (error: unknown) => this.notifier.error(this.language.translate(errorKey(error))),
    });
  }

  protected readonly formatPixKey = formatPixKey;
  protected readonly pixKeyType = pixKeyType;

  protected editPixKey(current: string | null): void {
    this.dialog
      .open<PixKeyDialog, string | null, boolean>(PixKeyDialog, { data: current })
      .afterClosed()
      .pipe(filter((saved) => saved === true))
      .subscribe(() => this.notifier.success(this.language.translate('settings.pix.saved')));
  }

  protected removePixKey(): void {
    this.auth.updatePixKey(null).subscribe({
      next: () => this.notifier.success(this.language.translate('settings.pix.removed')),
      error: (error: unknown) => this.notifier.error(this.language.translate(errorKey(error))),
    });
  }

  protected deleteAccount(): void {
    this.dialog
      .open<DeleteAccountDialog, void, boolean>(DeleteAccountDialog)
      .afterClosed()
      .pipe(filter((deleted) => deleted === true))
      .subscribe(() => {
        this.notifier.success(this.language.translate('settings.deleteAccount.done'));
        void this.router.navigate(['/login']);
      });
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
