import { DOCUMENT } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';
import { Group, GroupSummary } from '../models/api.models';

/** Thin, typed wrapper over the /groups endpoints. No state here: components own their state. */
@Injectable({ providedIn: 'root' })
export class GroupsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${inject(APP_CONFIG).apiUrl}/groups`;
  private readonly document = inject(DOCUMENT);

  listMine(): Observable<GroupSummary[]> {
    return this.http.get<GroupSummary[]>(this.baseUrl);
  }

  get(groupId: string): Observable<Group> {
    return this.http.get<Group>(`${this.baseUrl}/${groupId}`);
  }

  /** The currency is chosen afterwards, on the group's page. */
  create(name: string): Observable<Group> {
    return this.http.post<Group>(this.baseUrl, { name });
  }

  /** Renames the group and/or changes its currency (409 if it already has expenses). */
  /** `currency: null` keeps the current one. */
  update(groupId: string, changes: { name: string; currency: string | null }): Observable<Group> {
    return this.http.put<Group>(`${this.baseUrl}/${groupId}`, changes);
  }

  delete(groupId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${groupId}`);
  }

  /**
   * Adds someone by e-mail. Without an account they are invited: added as not confirmed (with `name`,
   * if given) and e-mailed a link to sign up, in the app's current language.
   */
  addMember(groupId: string, email: string, name?: string): Observable<Group> {
    return this.http.post<Group>(
      `${this.baseUrl}/${groupId}/members`,
      name ? { email, name } : { email },
      { headers: { 'Accept-Language': this.document.documentElement.lang || 'en' } },
    );
  }

  /**
   * Removes a member; with the current user's own id, they leave the group. 409 if the person still
   * owes or is owed money, 403 if someone other than the manager removes another member.
   */
  removeMember(groupId: string, userId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${groupId}/members/${userId}`);
  }

  /** Hands the group over to another member. Manager only. */
  transferOwnership(groupId: string, userId: string): Observable<Group> {
    return this.http.put<Group>(`${this.baseUrl}/${groupId}/owner`, { userId });
  }
}
