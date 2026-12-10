import { Component, Signal, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { TranslocoPipe } from '@jsverse/transloco';
import { Group } from '../../core/models/api.models';
import { MembersPanel } from './members-panel';

export interface MembersDialogData {
  /** The page's group: the list follows it as members are added, removed or the manager changes. */
  group: Signal<Group>;
  groupChange: (group: Group) => void;
  reload: () => void;
  /** The current user left the group. */
  left: () => void;
}

/** The group's members, opened from the member count next to the group's name. */
@Component({
  selector: 'app-members-dialog',
  imports: [MatDialogModule, MatButtonModule, MatIconModule, TranslocoPipe, MembersPanel],
  template: `
    <div class="title">
      <h2 mat-dialog-title>{{ 'members.title' | transloco }}</h2>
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
      <app-members-panel
        [group]="data.group()"
        (groupChange)="data.groupChange($event)"
        (reload)="data.reload()"
        (left)="leave()"
      />
    </mat-dialog-content>
  `,
  styleUrl: './panel-dialog.scss',
})
export class MembersDialog {
  protected readonly data = inject<MembersDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<MembersDialog>);

  protected leave(): void {
    this.dialogRef.close();
    this.data.left();
  }
}
