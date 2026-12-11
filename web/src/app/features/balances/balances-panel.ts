import { DatePipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { TranslocoPipe } from '@jsverse/transloco';
import { filter, switchMap } from 'rxjs';
import { ExpensesApi } from '../../core/api/expenses-api';
import { SettlementsApi } from '../../core/api/settlements-api';
import { AuthService } from '../../core/auth/auth.service';
import { errorKey } from '../../core/http/problem-details';
import { LanguageService } from '../../core/i18n/language';
import { MoneyPipe } from '../../core/i18n/money.pipe';
import {
  Group,
  MemberBalance,
  Settlement,
  SettlementRequest,
  Transfer,
} from '../../core/models/api.models';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/confirm-dialog';
import { todayIso } from '../expenses/expense-dialog';
import { PixDialog, PixDialogData } from './pix-dialog';
import { SettlementDialog, SettlementDialogData } from './settlement-dialog';
import { Notifier } from '../../shared/notifier';

/**
 * Who is owed, who owes, and the fewest payments that settle the group (computed by the API).
 * Payments made between members are recorded here and move the balances.
 */
@Component({
  selector: 'app-balances-panel',
  imports: [
    DatePipe,
    MoneyPipe,
    TranslocoPipe,
    MatIconModule,
    MatButtonModule,
    MatProgressBarModule,
    MatTooltipModule,
  ],
  templateUrl: './balances-panel.html',
  styleUrl: './balances-panel.scss',
})
export class BalancesPanel {
  private readonly expensesApi = inject(ExpensesApi);
  private readonly settlementsApi = inject(SettlementsApi);
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly notifier = inject(Notifier);
  protected readonly language = inject(LanguageService);

  readonly group = input.required<Group>();

  protected readonly balances = rxResource({
    params: () => this.group().id,
    stream: ({ params: groupId }) => this.expensesApi.balances(groupId),
  });

  protected readonly settlements = rxResource({
    params: () => this.group().id,
    stream: ({ params: groupId }) => this.settlementsApi.list(groupId),
  });

  protected readonly settled = computed(
    () => this.balances.hasValue() && this.balances.value().suggestedTransfers.length === 0,
  );

  private readonly memberNames = computed(
    () => new Map(this.group().members.map((member) => [member.id, member.name])),
  );

  protected readonly errorKey = errorKey;

  protected status(balance: MemberBalance): 'owed' | 'owes' | 'settled' {
    return balance.amount > 0 ? 'owed' : balance.amount < 0 ? 'owes' : 'settled';
  }

  protected abs(amount: number): number {
    return Math.abs(amount);
  }

  protected nameOf(userId: string): string {
    return this.memberNames().get(userId) ?? this.language.translate('expenses.formerMember');
  }

  /** From a suggested payment: everything pre-filled, usually just confirm. */
  protected markPaid(transfer: Transfer): void {
    this.record({
      fromUserId: transfer.fromUserId,
      toUserId: transfer.toUserId,
      amount: transfer.amount,
    });
  }

  /**
   * Shows the Pix code for this payment. Once the person says they paid, it is recorded as is: they
   * already confirmed the amount in their bank app.
   */
  protected payWithPix(transfer: Transfer): void {
    this.dialog
      .open<PixDialog, PixDialogData, boolean>(PixDialog, {
        data: { name: transfer.toName, pixKey: transfer.toPixKey!, amount: transfer.amount },
      })
      .afterClosed()
      .pipe(
        filter((paid) => paid === true),
        switchMap(() =>
          this.settlementsApi.create(this.group().id, {
            fromUserId: transfer.fromUserId,
            toUserId: transfer.toUserId,
            amount: transfer.amount,
            date: todayIso(),
          }),
        ),
      )
      .subscribe({
        next: () => this.done('balances.paymentRecorded'),
        error: (error: unknown) => this.showError(error),
      });
  }

  /**
   * Any other payment (a partial one, or between other members). Starts from a suggested payment,
   * preferably one the current user makes or receives.
   */
  protected recordPayment(): void {
    const me = this.auth.currentUser()?.id;
    const transfers = this.balances.hasValue() ? this.balances.value().suggestedTransfers : [];
    const suggestion =
      transfers.find((t) => t.fromUserId === me) ??
      transfers.find((t) => t.toUserId === me) ??
      transfers[0];
    if (suggestion) {
      this.record({ fromUserId: suggestion.fromUserId, toUserId: suggestion.toUserId });
    }
  }

  protected remove(settlement: Settlement): void {
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data: {
          title: this.language.translate('balances.deletePaymentTitle'),
          message: this.language.translate('balances.deletePaymentMessage'),
        },
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.settlementsApi.delete(settlement.id)),
      )
      .subscribe({
        next: () => this.done('balances.paymentDeleted'),
        error: (error: unknown) => this.showError(error),
      });
  }

  private record(prefill: Pick<SettlementDialogData, 'fromUserId' | 'toUserId' | 'amount'>): void {
    const data: SettlementDialogData = {
      ...prefill,
      balances: this.balances.hasValue() ? this.balances.value().balances : [],
      currency: this.group().currency!,
    };

    this.dialog
      .open<SettlementDialog, SettlementDialogData, SettlementRequest>(SettlementDialog, { data })
      .afterClosed()
      .pipe(
        filter(
          (request): request is SettlementRequest =>
            typeof request === 'object' && request !== null,
        ),
        switchMap((request) => this.settlementsApi.create(this.group().id, request)),
      )
      .subscribe({
        next: () => this.done('balances.paymentRecorded'),
        error: (error: unknown) => this.showError(error),
      });
  }

  private done(key: string): void {
    this.balances.reload();
    this.settlements.reload();
    this.notifier.success(this.language.translate(key));
  }

  private showError(error: unknown): void {
    this.notifier.error(this.language.translate(errorKey(error)));
  }
}
