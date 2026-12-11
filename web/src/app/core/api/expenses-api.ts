import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { APP_CONFIG } from '../config/app-config';
import { Expense, ExpenseRequest, GroupBalances } from '../models/api.models';

/** Expenses are created and listed under their group, then addressed by their own id. */
@Injectable({ providedIn: 'root' })
export class ExpensesApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(APP_CONFIG).apiUrl;

  list(groupId: string): Observable<Expense[]> {
    return this.http.get<Expense[]>(`${this.apiUrl}/groups/${groupId}/expenses`);
  }

  create(groupId: string, request: ExpenseRequest): Observable<Expense> {
    return this.http.post<Expense>(`${this.apiUrl}/groups/${groupId}/expenses`, request);
  }

  update(expenseId: string, request: ExpenseRequest): Observable<Expense> {
    return this.http.put<Expense>(`${this.apiUrl}/expenses/${expenseId}`, request);
  }

  delete(expenseId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/expenses/${expenseId}`);
  }

  /** Attaches a receipt (JPEG, PNG, WebP or PDF up to 5 MB), replacing any previous one. */
  attachReceipt(expenseId: string, file: Blob, fileName: string): Observable<Expense> {
    const form = new FormData();
    form.append('file', file, fileName);
    return this.http.put<Expense>(`${this.apiUrl}/expenses/${expenseId}/receipt`, form);
  }

  /** The receipt file (fetched with the token, so it can't be a plain link). */
  receipt(expenseId: string): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/expenses/${expenseId}/receipt`, { responseType: 'blob' });
  }

  removeReceipt(expenseId: string): Observable<Expense> {
    return this.http.delete<Expense>(`${this.apiUrl}/expenses/${expenseId}/receipt`);
  }

  balances(groupId: string): Observable<GroupBalances> {
    return this.http.get<GroupBalances>(`${this.apiUrl}/groups/${groupId}/balances`);
  }
}
