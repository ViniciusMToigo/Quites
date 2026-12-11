import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';

/**
 * Group cover photos, and reading any photo. The user's own photo is set through AuthService, which
 * keeps the session up to date.
 */
@Injectable({ providedIn: 'root' })
export class PhotosApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(APP_CONFIG).apiUrl;

  /** Manager only. */
  setGroup(groupId: string, photo: Blob): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/groups/${groupId}/photo`, form(photo));
  }

  removeGroup(groupId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/groups/${groupId}/photo`);
  }

  /**
   * A photo's file. `path` is "users/{id}" or "groups/{id}"; `photoId` goes in the address so a new
   * photo is never answered from the browser cache with the old one.
   */
  file(path: string, photoId: string): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/${path}/photo?v=${encodeURIComponent(photoId)}`, {
      responseType: 'blob',
    });
  }
}

function form(photo: Blob): FormData {
  const data = new FormData();
  data.append('file', photo, photo.type === 'image/jpeg' ? 'photo.jpg' : 'photo');
  return data;
}
