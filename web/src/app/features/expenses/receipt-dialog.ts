import { Component, DestroyRef, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { DomSanitizer, SafeUrl } from '@angular/platform-browser';
import { TranslocoPipe } from '@jsverse/transloco';
import { ExpensesApi } from '../../core/api/expenses-api';
import { Sharing } from '../../core/files/sharing';
import { errorKey } from '../../core/http/problem-details';
import { Expense } from '../../core/models/api.models';

const EXTENSIONS: Record<string, string> = {
  'image/jpeg': 'jpg',
  'image/png': 'png',
  'image/webp': 'webp',
  'application/pdf': 'pdf',
};

/** Shows an expense's receipt: photos right here, PDFs (and photos too) to download. */
@Component({
  selector: 'app-receipt-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, MatProgressBarModule, TranslocoPipe],
  template: `
    <h2 mat-dialog-title>{{ 'expenses.receiptTitle' | transloco }} · {{ expense.description }}</h2>
    <mat-dialog-content>
      @if (error(); as key) {
        <p class="error" role="alert">{{ key | transloco }}</p>
      } @else if (!blob()) {
        <mat-progress-bar
          mode="indeterminate"
          [attr.aria-label]="'expenses.receiptLoading' | transloco"
        />
      } @else if (imageUrl(); as url) {
        <img [src]="url" [alt]="'expenses.receiptTitle' | transloco" />
      } @else {
        <p class="pdf">
          <mat-icon aria-hidden="true">picture_as_pdf</mat-icon>
          {{ fileName }}
        </p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" mat-dialog-close>{{ 'common.close' | transloco }}</button>
      <button mat-flat-button type="button" [disabled]="!blob()" (click)="download()">
        <mat-icon>download</mat-icon>
        {{ 'expenses.downloadReceipt' | transloco }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    img {
      display: block;
      max-width: 100%;
      max-height: 65vh;
      margin: 0 auto;
      border-radius: var(--quites-radius-small);
    }
    .pdf {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .error {
      color: var(--mat-sys-error);
    }
  `,
})
export class ReceiptDialog {
  protected readonly expense = inject<Expense>(MAT_DIALOG_DATA);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly sharing = inject(Sharing);

  protected readonly blob = signal<Blob | null>(null);
  protected readonly imageUrl = signal<SafeUrl | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly fileName = `${
    this.expense.description
      .replace(/[^\p{L}\p{N} _-]+/gu, '')
      .trim()
      .slice(0, 60) || 'receipt'
  }.${EXTENSIONS[this.expense.receiptContentType ?? ''] ?? 'bin'}`;

  constructor() {
    let objectUrl: string | null = null;
    inject(DestroyRef).onDestroy(() => objectUrl && URL.revokeObjectURL(objectUrl));

    inject(ExpensesApi)
      .receipt(this.expense.id)
      .subscribe({
        next: (blob) => {
          this.blob.set(blob);
          if (blob.type.startsWith('image/')) {
            objectUrl = URL.createObjectURL(blob);
            this.imageUrl.set(this.sanitizer.bypassSecurityTrustUrl(objectUrl));
          }
        },
        error: (error: unknown) => this.error.set(errorKey(error)),
      });
  }

  protected download(): void {
    void this.sharing.saveFile(this.blob()!, this.fileName);
  }
}
