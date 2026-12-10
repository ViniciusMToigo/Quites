import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { LanguageService } from '../core/i18n/language';

/**
 * The app's short messages at the bottom of the screen: green when something worked (closes by
 * itself), red when something failed (stays until dismissed). Colors are in styles.scss.
 */
@Injectable({ providedIn: 'root' })
export class Notifier {
  private readonly snackBar = inject(MatSnackBar);
  private readonly language = inject(LanguageService);

  success(message: string): void {
    this.snackBar.open(message, undefined, { duration: 3000, panelClass: 'snack-success' });
  }

  error(message: string): void {
    this.snackBar.open(message, this.language.translate('common.dismiss'), {
      panelClass: 'snack-error',
    });
  }
}
