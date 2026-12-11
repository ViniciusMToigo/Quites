import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { TranslocoPipe } from '@jsverse/transloco';
import { renderSVG } from 'uqr';
import { LanguageService } from '../../core/i18n/language';
import { MoneyPipe } from '../../core/i18n/money.pipe';
import { formatPixKey, pixPaymentCode } from '../../core/pix/pix';
import { Notifier } from '../../shared/notifier';

export interface PixDialogData {
  name: string;
  /** A stored (normalized) Pix key. */
  pixKey: string;
  /** In reais. */
  amount: number;
}

/**
 * Paying someone with Pix: a QR code and the "copia e cola" code with the amount already filled in,
 * for any bank app. Closes with true when the person says they paid, so the payment gets recorded.
 */
@Component({
  selector: 'app-pix-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, MoneyPipe, TranslocoPipe],
  template: `
    <h2 mat-dialog-title>{{ 'balances.pix.title' | transloco: { name: data.name } }}</h2>
    <mat-dialog-content>
      <p class="amount">{{ data.amount | money: 'BRL' }}</p>
      <div
        class="qr"
        role="img"
        [attr.aria-label]="
          'balances.pix.qrLabel'
            | transloco: { amount: (data.amount | money: 'BRL'), name: data.name }
        "
        [innerHTML]="qr()"
      ></div>
      <p class="instructions">{{ 'balances.pix.instructions' | transloco }}</p>
      <p class="key">{{ 'balances.pix.key' | transloco: { key: key } }}</p>
      <button mat-stroked-button type="button" class="copy" (click)="copy()">
        <mat-icon>content_copy</mat-icon>
        {{ 'balances.pix.copy' | transloco }}
      </button>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>{{ 'common.close' | transloco }}</button>
      <button mat-flat-button type="button" class="paid" [mat-dialog-close]="true">
        <mat-icon>check</mat-icon>
        {{ 'balances.pix.paid' | transloco }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    mat-dialog-content {
      display: flex;
      flex-direction: column;
      align-items: center;
      text-align: center;
    }
    .amount {
      margin: 0 0 8px;
      font: var(--mat-sys-headline-small);
    }
    /* Always dark on white, even in dark mode: bank apps read it best that way. */
    .qr {
      width: min(240px, 60vw);
      padding: 8px;
      border-radius: var(--quites-radius-small);
      background: #fff;
      line-height: 0;
    }
    .qr ::ng-deep svg {
      width: 100%;
      height: auto;
    }
    .instructions {
      margin: 12px 0 4px;
      max-width: 320px;
    }
    .key {
      margin: 0 0 12px;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-small);
      overflow-wrap: anywhere;
    }
  `,
})
export class PixDialog {
  protected readonly data = inject<PixDialogData>(MAT_DIALOG_DATA);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly notifier = inject(Notifier);
  private readonly language = inject(LanguageService);

  protected readonly key = formatPixKey(this.data.pixKey);
  protected readonly code = pixPaymentCode({
    key: this.data.pixKey,
    name: this.data.name,
    amount: this.data.amount,
  });

  /** Our own SVG (only rects and a path from the QR library), so it is safe to insert as is. */
  protected readonly qr = computed(() =>
    this.sanitizer.bypassSecurityTrustHtml(renderSVG(this.code, { border: 1, ecc: 'M' })),
  );

  protected async copy(): Promise<void> {
    try {
      await navigator.clipboard.writeText(this.code);
      this.notifier.success(this.language.translate('balances.pix.copied'));
    } catch {
      this.notifier.error(this.language.translate('errors.unexpected'));
    }
  }
}
