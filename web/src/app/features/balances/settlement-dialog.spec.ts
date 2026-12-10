import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ALICE, BOB } from '../../../testing/test-config';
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

  const members = [ALICE, BOB];

  it('closes with the pre-filled payment', async () => {
    const { fixture, element, close } = await render({
      members,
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

  it('does not let someone pay themselves', async () => {
    const { fixture, element, close } = await render({
      members,
      currency: 'BRL',
      fromUserId: ALICE.id,
      toUserId: ALICE.id,
      amount: 30,
    });

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Pick two different people.');
  });
});
