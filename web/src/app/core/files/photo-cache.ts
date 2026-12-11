import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, shareReplay } from 'rxjs';
import { PhotosApi } from '../api/photos-api';

/**
 * Photos need the access token, so they can't be plain <img> addresses: each is fetched once and
 * kept as an object URL for the rest of the session (a new photo has a new photoId, so a new entry).
 */
@Injectable({ providedIn: 'root' })
export class PhotoCache {
  private readonly photosApi = inject(PhotosApi);
  private readonly urls = new Map<string, Observable<string | null>>();

  /** The photo's object URL, or null if it can't be loaded (the caller shows initials or an icon). */
  url(path: string, photoId: string): Observable<string | null> {
    const key = `${path}/${photoId}`;
    let url = this.urls.get(key);
    if (!url) {
      url = this.photosApi.file(path, photoId).pipe(
        map((blob) => URL.createObjectURL(blob)),
        catchError(() => of(null)),
        shareReplay(1),
      );
      this.urls.set(key, url);
    }
    return url;
  }
}
