import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { ALICE, BOB, TEST_CONFIG, TRIP } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { GroupBalances, Settlement } from '../../core/models/api.models';
import { BalancesPanel } from './balances-panel';
import { PixDialog, PixDialogData } from './pix-dialog';
import { SettlementDialogData } from './settlement-dialog';

describe('BalancesPanel', () => {
  let httpTesting: HttpTestingController;
  const balancesUrl = `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/balances`;
  const settlementsUrl = `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/settlements`;

  const bobOwesAlice: GroupBalances = {
    groupId: TRIP.id,
    balances: [
      { userId: ALICE.id, name: 'Alice', amount: 30 },
      { userId: BOB.id, name: 'Bob', amount: -30 },
    ],
    suggestedTransfers: [
      { fromUserId: BOB.id, fromName: 'Bob', toUserId: ALICE.id, toName: 'Alice', amount: 30 },
    ],
  };

  async function renderWith(balances: GroupBalances, settlements: Settlement[] = []) {
    TestBed.configureTestingModule({
      imports: [BalancesPanel],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(BalancesPanel);
    fixture.componentRef.setInput('group', TRIP);
    TestBed.tick(); // lets the resources start their requests

    httpTesting.expectOne(balancesUrl).flush(balances);
    httpTesting.expectOne(settlementsUrl).flush(settlements);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => httpTesting.verify());

  it('shows who pays whom and each balance', async () => {
    const { element } = await renderWith(bobOwesAlice);

    const transfer = element.querySelector('.transfer')!.textContent!.replace(/\s+/g, ' ');
    expect(transfer).toContain('Bob');
    expect(transfer).toContain('Alice');
    expect(transfer).toContain('R$30.00');

    const balances = Array.from(element.querySelectorAll('.balance')).map((li) =>
      li.textContent!.replace(/\s+/g, ' ').trim(),
    );
    expect(balances).toEqual(['Alice gets back R$30.00', 'Bob owes R$30.00']);
  });

  it('says everyone is settled when there is nothing to pay, with no payment to record', async () => {
    const { element } = await renderWith({
      groupId: TRIP.id,
      balances: [{ userId: ALICE.id, name: 'Alice', amount: 0 }],
      suggestedTransfers: [],
    });

    expect(element.textContent).toContain('Everyone is settled up.');
    expect(element.querySelector('.balance')!.textContent).toContain('settled');
    expect(element.querySelector('.record')).toBeNull();
  });

  it('records a suggested payment pre-filled, then refreshes the balances', async () => {
    const { fixture, element } = await renderWith(bobOwesAlice);
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({
      afterClosed: () =>
        of({ fromUserId: BOB.id, toUserId: ALICE.id, amount: 30, date: '2026-11-04' }),
    } as never);

    element.querySelector<HTMLButtonElement>('.mark-paid')!.click();

    const data = open.mock.calls[0][1]!.data as SettlementDialogData;
    expect(data).toMatchObject({
      fromUserId: BOB.id,
      toUserId: ALICE.id,
      amount: 30,
      currency: 'BRL',
    });
    const request = httpTesting.expectOne({ method: 'POST', url: settlementsUrl });
    expect(request.request.body).toEqual({
      fromUserId: BOB.id,
      toUserId: ALICE.id,
      amount: 30,
      date: '2026-11-04',
    });
    request.flush({ id: 's1', groupId: TRIP.id, ...request.request.body });
    TestBed.tick(); // the resources reload

    httpTesting.expectOne(balancesUrl).flush({ ...bobOwesAlice, suggestedTransfers: [] });
    httpTesting.expectOne(settlementsUrl).flush([]);
    await fixture.whenStable();
    expect(element.textContent).toContain('Everyone is settled up.');
  });

  it('lists the payments already made', async () => {
    const { element } = await renderWith(bobOwesAlice, [
      {
        id: 's1',
        groupId: TRIP.id,
        fromUserId: BOB.id,
        toUserId: ALICE.id,
        amount: 10,
        date: '2026-11-04',
      },
    ]);

    const payment = element.querySelector('.payment')!.textContent!.replace(/\s+/g, ' ');
    expect(payment).toContain('Bob paid Alice');
    expect(payment).toContain('R$10.00');
  });
  it('offers paying with Pix only where the API sent a key, and records the payment once paid', async () => {
    const withPix: GroupBalances = {
      ...bobOwesAlice,
      suggestedTransfers: [{ ...bobOwesAlice.suggestedTransfers[0], toPixKey: '+5511987654321' }],
    };
    const { fixture, element } = await renderWith(withPix);
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({
      afterClosed: () => of(true),
    } as never);

    element.querySelector<HTMLButtonElement>('.pay-pix')!.click();

    expect(open.mock.calls[0][0]).toBe(PixDialog);
    expect(open.mock.calls[0][1]!.data as PixDialogData).toEqual({
      name: 'Alice',
      pixKey: '+5511987654321',
      amount: 30,
    });
    const request = httpTesting.expectOne({ method: 'POST', url: settlementsUrl });
    expect(request.request.body).toMatchObject({
      fromUserId: BOB.id,
      toUserId: ALICE.id,
      amount: 30,
    });
    request.flush({ id: 's1', groupId: TRIP.id, ...request.request.body });
    TestBed.tick();
    httpTesting.expectOne(balancesUrl).flush({ ...bobOwesAlice, suggestedTransfers: [] });
    httpTesting.expectOne(settlementsUrl).flush([]);
    await fixture.whenStable();
  });

  it('has no Pix button without a key', async () => {
    const { element } = await renderWith(bobOwesAlice);

    expect(element.querySelector('.pay-pix')).toBeNull();
  });
});
