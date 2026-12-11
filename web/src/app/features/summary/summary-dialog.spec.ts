import { ALICE, BOB } from '../../../testing/test-config';
import { Expense } from '../../core/models/api.models';
import { totalsByCategory } from './summary-dialog';

describe('totalsByCategory', () => {
  const expense = (description: string, amount: number, mine: number): Expense => ({
    id: description,
    groupId: 'g',
    description,
    amount,
    date: '2026-12-01',
    paidByUserId: ALICE.id,
    splitMethod: 'Equal',
    shares: [
      { userId: ALICE.id, amount: mine, value: null },
      { userId: BOB.id, amount: amount - mine, value: null },
    ],
  });
  const expenses = [
    expense('Supermarket', 300, 150),
    expense('Pizza', 100, 80),
    expense('Bakery', 100, 0),
  ];

  it('adds up the whole group, biggest category first', () => {
    expect(totalsByCategory(expenses, null)).toEqual([
      { category: 'groceries', total: 400, percent: 80 },
      { category: 'restaurants', total: 100, percent: 20 },
    ]);
  });

  it("adds up only the user's own part", () => {
    const mine = totalsByCategory(expenses, ALICE.id);

    expect(mine.map((row) => [row.category, row.total])).toEqual([
      ['groceries', 150],
      ['restaurants', 80],
    ]);
  });
});
