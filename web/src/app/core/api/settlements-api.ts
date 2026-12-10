import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';
import { Settlement, SettlementRequest } from '../models/api.models';

/** Payments between members ("Bob paid Alice"): recorded under their group, deleted by id. */
@Injectable({ providedIn: 'root' })
export class SettlementsApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(APP_CONFIG).apiUrl;

  list(groupId: string): Observable<Settlement[]> {
    return this.http.get<Settlement[]>(`${this.apiUrl}/groups/${groupId}/settlements`);
  }

  create(groupId: string, request: SettlementRequest): Observable<Settlement> {
    return this.http.post<Settlement>(`${this.apiUrl}/groups/${groupId}/settlements`, request);
  }

  delete(settlementId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/settlements/${settlementId}`);
  }
}
