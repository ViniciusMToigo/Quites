import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { of, switchMap } from 'rxjs';
import { PhotoCache } from '../core/files/photo-cache';

/** A group's cover photo as a wide banner; renders nothing while loading or without a photo. */
@Component({
  selector: 'app-cover-photo',
  template: `
    @if (url(); as src) {
      <img [src]="src" alt="" />
    }
  `,
  styles: `
    :host {
      display: block;
    }
    img {
      display: block;
      width: 100%;
      aspect-ratio: 3 / 1;
      object-fit: cover;
      border-radius: var(--quites-radius-card);
    }
  `,
  host: { 'aria-hidden': 'true' },
})
export class CoverPhoto {
  private readonly cache = inject(PhotoCache);

  readonly groupId = input.required<string>();
  readonly photoId = input<string | null | undefined>(null);

  protected readonly url = toSignal(
    toObservable(computed(() => ({ id: this.groupId(), photoId: this.photoId() }))).pipe(
      switchMap(({ id, photoId }) =>
        photoId ? this.cache.url(`groups/${id}`, photoId) : of(null),
      ),
    ),
    { initialValue: null },
  );
}
