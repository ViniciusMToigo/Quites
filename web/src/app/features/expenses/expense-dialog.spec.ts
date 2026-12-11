import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ALICE, BOB } from '../../../testing/test-config';
import { ExpenseDialog, ExpenseDialogData, todayIso } from './expense-dialog';

/** The dialog's result, whose request contains these fields. */
function expectRequest(fields: object) {
  return expect.objectContaining({ request: expect.objectContaining(fields) });
}

describe('ExpenseDialog', () => {
  async function render(data: ExpenseDialogData) {
    const close = vi.fn();
    TestBed.configureTestingModule({
      imports: [ExpenseDialog],
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    const fixture = TestBed.createComponent(ExpenseDialog);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, close };
  }

  async function chooseMethod(fixture: ComponentFixture<ExpenseDialog>, label: string) {
    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(
      MatSelectHarness.with({ ancestor: '.split' }),
    );
    await select.clickOptions({ text: new RegExp(`^${label}`) });
  }

  function type(element: HTMLElement, selector: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  it('formats today as yyyy-MM-dd in local time', () => {
    expect(todayIso(new Date(2026, 0, 5, 23, 59))).toBe('2026-01-05');
  });

  it('returns a trimmed request with a numeric amount', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', '  Groceries  ');
    type(element, 'input[formControlName=amount]', '42.50');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).toHaveBeenCalledWith({
      request: {
        description: 'Groceries',
        amount: 42.5,
        date: todayIso(),
        paidByUserId: ALICE.id,
        split: { method: 'Equal', participants: [{ userId: ALICE.id }, { userId: BOB.id }] },
        // Not picked by hand: the app works it out from the description.
        category: null,
      },
      receipt: undefined,
    });
  });

  it('previews each part and sends a split by percentage', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', 'Electricity');
    type(element, 'input[formControlName=amount]', '250');
    await chooseMethod(fixture, 'By percentage');
    await fixture.whenStable();
    const values = element.querySelectorAll<HTMLInputElement>('.value input');
    expect([...values].map((input) => input.value)).toEqual(['50', '50']);

    values[0].value = '40';
    values[0].dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(element.querySelector('.problem')!.textContent).toContain('10% left to assign.');

    values[1].value = '60';
    values[1].dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(element.querySelector('.problem')).toBeNull();
    const amounts = [...element.querySelectorAll('.people .amount')].map((a) =>
      a.textContent!.trim(),
    );
    expect(amounts).toEqual(['R$100.00', 'R$150.00']);

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).toHaveBeenCalledWith(
      expectRequest({
        split: {
          method: 'Percentage',
          participants: [
            { userId: ALICE.id, value: 40 },
            { userId: BOB.id, value: 60 },
          ],
        },
      }),
    );
  });

  it('caps an amount at what is left of the total', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', 'Dinner');
    type(element, 'input[formControlName=amount]', '100');
    await chooseMethod(fixture, 'By amounts');
    const values = element.querySelectorAll<HTMLInputElement>('.value input');
    expect([...values].map((input) => input.value)).toEqual(['', '']);

    type(element, '.people li:nth-child(1) .value input', '150');
    expect(values[0].value).toBe('100');

    type(element, '.people li:nth-child(1) .value input', '70');
    type(element, '.people li:nth-child(2) .value input', '45.5');
    await fixture.whenStable();
    expect(values[1].value).toBe('30');

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    expect(close).toHaveBeenCalledWith(
      expectRequest({
        split: {
          method: 'Exact',
          participants: [
            { userId: ALICE.id, value: 70 },
            { userId: BOB.id, value: 30 },
          ],
        },
      }),
    );
  });

  it('leaves out who is unchecked and does not save an invalid split', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', 'Taxi');
    type(element, 'input[formControlName=amount]', '30');
    const checkboxes = element.querySelectorAll<HTMLInputElement>('.people input[type=checkbox]');
    checkboxes[0].click();
    checkboxes[1].click();
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).not.toHaveBeenCalled();
    expect(element.querySelector('.problem.error')!.textContent).toContain(
      'Choose at least one person.',
    );

    checkboxes[1].click();
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();

    expect(close).toHaveBeenCalledWith(
      expectRequest({ split: { method: 'Equal', participants: [{ userId: BOB.id }] } }),
    );
  });

  it('rejects amounts with more than two decimals', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', 'Coffee');
    type(element, 'input[formControlName=amount]', '10.001');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Use at most two decimal places.');
  });

  it('starts with the existing values when editing', async () => {
    const { element } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
      expense: {
        id: 'e1',
        groupId: 'g1',
        description: 'Dinner',
        amount: 90,
        date: '2026-11-01',
        paidByUserId: BOB.id,
        splitMethod: 'Shares',
        shares: [{ userId: BOB.id, amount: 90, value: 2 }],
      },
    });

    expect(element.querySelector('h2')!.textContent).toContain('Edit expense');
    expect(
      element.querySelector<HTMLInputElement>('input[formControlName=description]')!.value,
    ).toBe('Dinner');
    expect(element.querySelector<HTMLInputElement>('input[type=date]')!.value).toBe('2026-11-01');
    const checkboxes = element.querySelectorAll<HTMLInputElement>('.people input[type=checkbox]');
    expect([...checkboxes].map((box) => box.checked)).toEqual([false, true]);
    expect(element.querySelector<HTMLInputElement>('.value input')!.value).toBe('2');
  });

  it('only accepts whole amounts in a currency without cents', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'JPY',
      defaultPayerId: ALICE.id,
    });

    expect(element.textContent).toContain('Amount (¥)');
    type(element, 'input[formControlName=description]', 'Ramen');
    type(element, 'input[formControlName=amount]', '1500.5');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    expect(close).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Use whole numbers in this currency.');
  });
  it('picks the category from the description until one is chosen by hand', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
    });

    type(element, 'input[formControlName=description]', 'Uber to the airport');
    await fixture.whenStable();
    expect(element.querySelector('.category')!.textContent).toContain('Transport');
    expect(element.querySelector('.category')!.textContent).toContain(
      'Picked from the description',
    );

    type(element, 'input[formControlName=amount]', '30');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
    expect(close).toHaveBeenCalledWith(expectRequest({ category: null }));
  });

  it('keeps a category chosen by hand and returns a picked receipt', async () => {
    const { fixture, element, close } = await render({
      members: [ALICE, BOB],
      currency: 'BRL',
      defaultPayerId: ALICE.id,
      expense: {
        id: 'e1',
        groupId: 'g',
        description: 'Pizza',
        amount: 60,
        date: '2026-11-04',
        paidByUserId: ALICE.id,
        splitMethod: 'Equal',
        shares: [
          { userId: ALICE.id, amount: 30, value: null },
          { userId: BOB.id, amount: 30, value: null },
        ],
        category: 'groceries',
      },
    });
    const file = new File(['x'], 'nota.jpg', { type: 'image/jpeg' });
    const input = element.querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(input, 'files', { value: [file] });
    input.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(element.textContent).toContain('nota.jpg');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();
    expect(close).toHaveBeenCalledWith({
      request: expect.objectContaining({ category: 'groceries' }),
      receipt: file,
    });
  });
});
