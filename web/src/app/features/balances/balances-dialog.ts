import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { TranslocoPipe } from '@jsverse/transloco';
import { Group } from '../../core/models/api.models';
import { BalancesPanel } from './balances-panel';

/** The group's balances and payments, opened from "You get back…" / "You owe…" on the group page. */
@Component({
  selector: 'app-balances-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, TranslocoPipe, BalancesPanel],
  template: `
    <div class="title">
      <h2 mat-dialog-title>{{ 'balances.dialogTitle' | transloco }}</h2>
      <button
        mat-icon-button
        type="button"
        mat-dialog-close
        [attr.aria-label]="'common.close' | transloco"
      >
        <mat-icon>close</mat-icon>
      </button>
    </div>
    <mat-dialog-content>
      <app-balances-panel [group]="group" />
    </mat-dialog-content>
  `,
  styleUrl: '../groups/panel-dialog.scss',
})
export class BalancesDialog {
  protected readonly group = inject<Group>(MAT_DIALOG_DATA);
}
