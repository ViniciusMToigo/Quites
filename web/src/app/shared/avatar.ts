import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { of, switchMap } from 'rxjs';
import { PhotoCache } from '../core/files/photo-cache';

/**
 * A round picture: the person's (or group's) photo, else their initials, else an icon.
 * `path` is "users/{id}" or "groups/{id}".
 */
@Component({
  selector: 'app-avatar',
  imports: [MatIconModule],
  template: `
    @if (url(); as src) {
      <img [src]="src" alt="" />
    } @else if (initials()) {
      <span class="initials">{{ initials() }}</span>
    } @else {
      <mat-icon>{{ icon() }}</mat-icon>
    }
  `,
  styles: `
    :host {
      display: inline-grid;
      place-items: center;
      /* Inline (e.g. inside a button's label): centred on the text line, not sitting on its baseline. */
      vertical-align: middle;
      flex-shrink: 0;
      width: var(--avatar-size, 40px);
      height: var(--avatar-size, 40px);
      border-radius: 50%;
      overflow: hidden;
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
      font: var(--mat-sys-title-small);
      font-size: calc(var(--avatar-size, 40px) * 0.4);
      user-select: none;
    }
    img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
    mat-icon {
      width: 60%;
      height: 60%;
      font-size: calc(var(--avatar-size, 40px) * 0.6);
    }
  `,
  host: { 'aria-hidden': 'true' },
})
export class Avatar {
  private readonly cache = inject(PhotoCache);

  readonly path = input.required<string>();
  readonly photoId = input<string | null | undefined>(null);
  /** For the initials when there is no photo; leave empty to show the icon instead. */
  readonly name = input<string>('');
  readonly icon = input<string>('person');

  protected readonly initials = computed(() =>
    this.name()
      .trim()
      .split(/\s+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((word) => word[0]!.toUpperCase())
      .join(''),
  );

  protected readonly url = toSignal(
    toObservable(computed(() => ({ path: this.path(), photoId: this.photoId() }))).pipe(
      switchMap(({ path, photoId }) => (photoId ? this.cache.url(path, photoId) : of(null))),
    ),
    { initialValue: null },
  );
}
