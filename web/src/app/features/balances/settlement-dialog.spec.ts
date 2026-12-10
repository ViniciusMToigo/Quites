import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ALICE, BOB } from '../../../testing/test-config';
import { MemberBalance } from '../../core/models/api.models';
import { todayIso } from '../expenses/expense-dialog';
import { SettlementDialog, SettlementDialogData } from './settlement-dialog';

describe('SettlementDialog', () => {
  async function render(data: SettlementDialogData) {
    const close = vi.fn();
    TestBed.configureTestingModule({
      imports: [SettlementDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    const fixture = TestBed.createComponent(SettlementDialog);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, close };
  }

  const CAROL_ID = 'carol-id';
  // Alice gets back 50; Bob owes 30 and Carol owes 20.
  const balances: MemberBalance[] = [
    { userId: ALICE.id, name: 'Alice', amount: 50 },
    { userId: BOB.id, name: 'Bob', amount: -30 },
    { userId: CAROL_ID, name: 'Carol', amount: -20 },
  ];

  it('closes with the pre-filled payment', async () => {
    const { fixture, element, close } = await render({
      balances,
      currency: 'BRL',
      fromUserId: BOB.id,
      toUserId: ALICE.id,
      amount: 30,
    });

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).toHaveBeenCalledWith({
      fromUserId: BOB.id,
      toUserId: ALICE.id,
      amount: 30,
      date: todayIso(),
    });
  });

  it('only lets who owes pay, and who is owed receive', async () => {
    const { fixture } = await render({
      balances,
      currency: 'BRL',
      fromUserId: ALICE.id,
      toUserId: ALICE.id,
    });
    const loader = TestbedHarnessEnvironment.documentRootLoader(fixture);
    const [from, to] = await loader.getAllHarnesses(MatSelectHarness);

    await from.open();
    expect(await Promise.all((await from.getOptions()).map((o) => o.getText()))).toEqual([
      'Bob · owes R$30.00',
      'Carol · owes R$20.00',
    ]);
    await from.close();
    await to.open();
    expect(await Promise.all((await to.getOptions()).map((o) => o.getText()))).toEqual([
      'Alice · gets back R$50.00',
    ]);
    // Alice can't pay, so the first person who owes is picked instead.
    expect(await from.getValueText()).toBe('Bob · owes R$30.00');
  });

  it('brings an amount over what is owed down to the most it can be', async () => {
    const { fixture, element, close } = await render({
      balances,
      currency: 'BRL',
      fromUserId: BOB.id,
      toUserId: ALICE.id,
    });

    expect(element.textContent).toContain('Up to R$30.00');
    const amount = element.querySelector<HTMLInputElement>('input[formControlName=amount]')!;
    amount.value = '45';
    amount.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(amount.value).toBe('30');

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    expect(close).toHaveBeenCalledWith(expect.objectContaining({ amount: 30 }));
  });
});
