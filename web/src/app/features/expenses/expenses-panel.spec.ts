import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { ALICE, BOB, TEST_CONFIG, TRIP, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { Expense } from '../../core/models/api.models';
import { BalancesDialog } from '../balances/balances-dialog';
import { ExpensesPanel } from './expenses-panel';

describe('ExpensesPanel', () => {
  let httpTesting: HttpTestingController;

  const dinner: Expense = {
    id: 'e1',
    groupId: TRIP.id,
    description: 'Dinner',
    amount: 90,
    date: '2026-11-04',
    paidByUserId: BOB.id,
    splitMethod: 'Equal',
    shares: [
      { userId: ALICE.id, amount: 45, value: null },
      { userId: BOB.id, amount: 45, value: null },
    ],
  };

  let fixture: ComponentFixture<ExpensesPanel>;

  /** Opens every expense, to see its details. */
  async function expandAll(element: HTMLElement): Promise<void> {
    element.querySelectorAll<HTMLButtonElement>('.summary').forEach((button) => button.click());
    await fixture.whenStable();
  }

  /** Alice's balance in the group: positive, she gets money back; negative, she owes. */
  async function renderWith(expenses: Expense[], group = TRIP, aliceBalance = 0) {
    localStorage.setItem('quites.session', JSON.stringify(sessionFor(ALICE)));
    TestBed.configureTestingModule({
      imports: [ExpensesPanel],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(ExpensesPanel);
    fixture.componentRef.setInput('group', group);
    TestBed.tick();

    httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/expenses`).flush(expenses);
    if (group.currency) {
      httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/balances`).flush({
        groupId: TRIP.id,
        balances: [
          { userId: ALICE.id, name: 'Alice', amount: aliceBalance },
          { userId: BOB.id, name: 'Bob', amount: -aliceBalance },
        ],
        suggestedTransfers: [],
      });
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  afterEach(() => {
    httpTesting.verify();
    localStorage.clear();
  });

  it('searches by text without accents, by category and by person', async () => {
    const element = await renderWith([
      dinner,
      {
        ...dinner,
        id: 'e2',
        description: 'Pão de açúcar',
        paidByUserId: ALICE.id,
        shares: [{ userId: ALICE.id, amount: 90, value: null }],
      },
      { ...dinner, id: 'e3', description: 'Uber' },
    ]);
    const shown = () =>
      [...element.querySelectorAll('.expense .description')].map((e) => e.textContent!.trim());
    const search = element.querySelector<HTMLInputElement>('.search input')!;

    search.value = 'acucar';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(shown()).toEqual(['Pão de açúcar']);
    expect(element.querySelector('.found')!.textContent).toContain('1 found');

    search.value = 'transport'; // the category's name matches too
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(shown()).toEqual(['Uber']);

    element.querySelector<HTMLButtonElement>('.clear-filters')!.click();
    await fixture.whenStable();
    expect(shown()).toHaveLength(3);
    expect(element.querySelector('.found')).toBeNull();
  });

  it('shows each expense closed: what it is and what it means for the current user', async () => {
    const element = await renderWith([
      dinner,
      { ...dinner, id: 'e2', description: 'Groceries', paidByUserId: ALICE.id },
      { ...dinner, id: 'e3', description: 'Taxi', amount: 30, shares: [] },
    ]);

    const items = element.querySelectorAll('.expense');
    expect(items).toHaveLength(3);
    expect(items[0].querySelector('.description')!.textContent).toContain('Dinner');
    expect(items[0].querySelector('.details')).toBeNull();
    // Bob paid: Alice owes her R$45 share (red).
    expect(items[0].querySelector('.mine.pay')!.textContent).toContain('you owe');
    expect(items[0].querySelector('.mine')!.textContent).toContain('R$45.00');
    // Alice paid: she gets back Bob's R$45 (green).
    expect(items[1].querySelector('.mine.receive')!.textContent).toContain('you get back');
    expect(items[1].querySelector('.mine')!.textContent).toContain('R$45.00');
    expect(items[2].querySelector('.mine')!.textContent).toContain('you are not part of it');
  });

  it('shows the month, the date, who paid and the total before opening', async () => {
    const element = await renderWith([
      dinner,
      { ...dinner, id: 'e2', paidByUserId: ALICE.id },
      { ...dinner, id: 'e3', date: '2026-10-20' },
    ]);

    expect([...element.querySelectorAll('.month')].map((h) => h.textContent!.trim())).toEqual([
      'November 2026',
      'October 2026',
    ]);
    const [first, second] = [...element.querySelectorAll('.expense')];
    expect(first.querySelector('.day-month')!.textContent!.trim()).toBe('Nov');
    expect(first.querySelector('.day-number')!.textContent!.trim()).toBe('04');
    expect(first.querySelector('.paid')!.textContent).toContain('Bob paid R$90.00');
    expect(second.querySelector('.paid')!.textContent).toContain('You paid R$90.00');
  });

  it('opens an expense to show what it means for each person', async () => {
    const element = await renderWith([dinner]);

    const summary = element.querySelector<HTMLButtonElement>('.summary')!;
    expect(summary.getAttribute('aria-expanded')).toBe('false');
    await expandAll(element);

    expect(summary.getAttribute('aria-expanded')).toBe('true');
    const shares = [...element.querySelectorAll('.shares li')].map((li) =>
      [...li.querySelectorAll('span')].map((span) => span.textContent!.trim()).join(' '),
    );
    // Bob paid: he gets back Alice's part (green); Alice owes it (red). Only the amounts are colored.
    expect(shares).toEqual(['Bob gets back R$45.00', 'You owe R$45.00']);
    expect(element.querySelector('.shares .receive')!.textContent).toContain('gets back');
    expect(element.querySelector('.shares .pay')!.textContent).toContain('owe');
    expect(element.querySelector('.shares li.receive, .shares li.pay')).toBeNull();
    expect(element.textContent).toContain('Edit');
    expect(element.textContent).toContain('Delete');
  });

  it.each([
    [30, 'You get back R$30.00', 'receive'],
    [-12.5, 'You owe R$12.50', 'pay'],
    [0, 'You are settled up in this group', null],
  ])('shows the current user balance in the group (%s)', async (balance, text, cssClass) => {
    const element = await renderWith([], TRIP, balance);

    const shown = element.querySelector('.my-balance')!;
    expect(shown.textContent).toContain(text);
    expect(shown.classList.contains('receive')).toBe(cssClass === 'receive');
    expect(shown.classList.contains('pay')).toBe(cssClass === 'pay');
  });

  it('says how an expense was split unless it is equal among everyone, and when you are left out', async () => {
    const element = await renderWith([
      dinner,
      {
        ...dinner,
        id: 'e2',
        description: 'Wine',
        splitMethod: 'Percentage',
        shares: [
          { userId: ALICE.id, amount: 30, value: 30 },
          { userId: BOB.id, amount: 60, value: 70 },
        ],
      },
      {
        ...dinner,
        id: 'e3',
        description: 'Taxi',
        shares: [{ userId: BOB.id, amount: 90, value: null }],
      },
    ]);
    await expandAll(element);

    const items = element.querySelectorAll('.expense');
    expect(items[0].textContent).not.toContain('split');
    expect(items[1].textContent).toContain('split by percentage');
    expect(items[2].textContent).toContain('split among 1');
    expect(items[2].textContent).toContain('you are not part of it');
  });

  it('opens the balances from the current user balance, and refreshes it afterwards', async () => {
    const element = await renderWith([], TRIP, 30);
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({
      afterClosed: () => of(undefined),
    } as never);

    element.querySelector<HTMLButtonElement>('.my-balance')!.click();

    expect(open.mock.calls[0][0]).toBe(BalancesDialog);
    expect(open.mock.calls[0][1]!.data).toEqual(TRIP);
    TestBed.tick();
    httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/balances`).flush({
      groupId: TRIP.id,
      balances: [],
      suggestedTransfers: [],
    });
  });

  it('shows an empty state when there are no expenses', async () => {
    const element = await renderWith([]);

    expect(element.textContent).toContain('No expenses yet');
  });

  it('asks for the currency before any expense can be added', async () => {
    // TRIP's creator is Alice, the logged-in user.
    const element = await renderWith([], { ...TRIP, currency: null });

    expect(element.querySelector('.currency-needed')!.textContent).toContain(
      'Choose the group’s currency to start adding expenses.',
    );
    expect(element.textContent).not.toContain('Add expense');
  });
});

// Regression: the Cancel button closes the dialog with '' (not undefined), which used to be
// posted to the API as a text/plain body and came back as 415 Unsupported Media Type.
describe('ExpensesPanel dialog results', () => {
  let httpTesting: HttpTestingController;
  const expensesUrl = `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/expenses`;
  const balancesUrl = `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/balances`;
  const noBalances = { groupId: TRIP.id, balances: [], suggestedTransfers: [] };

  async function renderWithDialogResult(result: unknown) {
    localStorage.setItem('quites.session', JSON.stringify(sessionFor(ALICE)));
    TestBed.configureTestingModule({
      imports: [ExpensesPanel],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
        { provide: MatDialog, useValue: { open: () => ({ afterClosed: () => of(result) }) } },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(ExpensesPanel);
    fixture.componentRef.setInput('group', TRIP);
    TestBed.tick();
    httpTesting.expectOne({ method: 'GET', url: expensesUrl }).flush([]);
    httpTesting.expectOne({ method: 'GET', url: balancesUrl }).flush(noBalances);
    await fixture.whenStable();

    const addButton = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'),
    ).find((button) => button.textContent?.includes('Add expense'))!;
    addButton.click();
    await fixture.whenStable();
  }

  afterEach(() => {
    httpTesting.verify();
    localStorage.clear();
  });

  it.each([
    ['Cancel button', ''],
    ['Escape or backdrop click', undefined],
  ])('does not call the API when the dialog is dismissed (%s)', async (_how, result) => {
    await renderWithDialogResult(result);

    httpTesting.expectNone({ method: 'POST', url: expensesUrl });
  });

  it('posts the expense as JSON when the dialog is saved', async () => {
    const request = {
      description: 'Dinner',
      amount: 90,
      date: '2026-11-04',
      paidByUserId: ALICE.id,
    };

    await renderWithDialogResult({ request });

    const post = httpTesting.expectOne({ method: 'POST', url: expensesUrl });
    expect(post.request.body).toEqual(request);
    post.flush({ ...request, id: 'e1', groupId: TRIP.id, splitMethod: 'Equal', shares: [] });
    TestBed.tick(); // the list reloads after a successful save
    httpTesting.expectOne({ method: 'GET', url: expensesUrl }).flush([]);
    httpTesting.expectOne({ method: 'GET', url: balancesUrl }).flush(noBalances);
  });

  it('attaches the picked receipt once the expense is saved', async () => {
    const request = {
      description: 'Dinner',
      amount: 90,
      date: '2026-11-04',
      paidByUserId: ALICE.id,
    };
    const receipt = new File(['%PDF'], 'nota.pdf', { type: 'application/pdf' });

    await renderWithDialogResult({ request, receipt });

    httpTesting
      .expectOne({ method: 'POST', url: expensesUrl })
      .flush({ ...request, id: 'e1', groupId: TRIP.id, splitMethod: 'Equal', shares: [] });
    await new Promise((resolve) => setTimeout(resolve)); // the file is read before upload
    const upload = httpTesting.expectOne({
      method: 'PUT',
      url: `${TEST_CONFIG.apiUrl}/expenses/e1/receipt`,
    });
    expect((upload.request.body as FormData).get('file')).toBeInstanceOf(Blob);
    upload.flush({});
    TestBed.tick();
    httpTesting.expectOne({ method: 'GET', url: expensesUrl }).flush([]);
    httpTesting.expectOne({ method: 'GET', url: balancesUrl }).flush(noBalances);
  });
});
