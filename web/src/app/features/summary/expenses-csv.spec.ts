import { ALICE, BOB } from '../../../testing/test-config';
import { Expense } from '../../core/models/api.models';
import { csvFileName, expensesCsv } from './expenses-csv';

describe('expensesCsv', () => {
  const t = (key: string, params?: Record<string, unknown>) =>
    params?.['name'] ? `${key}:${params['name']}` : key;
  const dinner: Expense = {
    id: 'e1',
    groupId: 'g',
    description: 'Jantar; "especial"',
    amount: 90.5,
    date: '2026-12-04',
    paidByUserId: ALICE.id,
    splitMethod: 'Equal',
    shares: [
      { userId: ALICE.id, amount: 45.25, value: null },
      { userId: BOB.id, amount: 45.25, value: null },
    ],
  };

  it('uses ";" and decimal commas in Portuguese, quoting cells that need it', () => {
    const csv = expensesCsv([dinner], [ALICE, BOB], {
      locale: 'pt-BR',
      currency: 'BRL',
      t,
      formerMember: 'Ex-membro',
    });

    const [header, line] = csv.replace('﻿', '').trim().split('\r\n');
    expect(csv.startsWith('﻿')).toBe(true);
    expect(header).toBe(
      'csv.date;csv.description;csv.category;csv.amount;csv.currency;csv.paidBy;csv.share:Alice;csv.share:Bob',
    );
    expect(line).toBe(
      '04/12/2026;"Jantar; ""especial""";categories.restaurants;90,50;BRL;Alice;45,25;45,25',
    );
  });

  it('uses "," and decimal points in English, and names people who left', () => {
    const csv = expensesCsv([dinner], [ALICE], {
      locale: 'en',
      currency: 'BRL',
      t,
      formerMember: 'Former member',
    });

    expect(csv).toContain('csv.share:Former member');
    expect(csv).toContain(',90.50,BRL,Alice,45.25,45.25');
  });

  it('keeps spreadsheet formulas out', () => {
    const csv = expensesCsv([{ ...dinner, description: '=HYPERLINK("x")' }], [ALICE, BOB], {
      locale: 'en',
      currency: 'BRL',
      t,
      formerMember: '',
    });

    expect(csv).toContain(`"'=HYPERLINK(""x"")"`);
  });

  it('names the file after the group and the day', () => {
    expect(csvFileName('Viagem à Floripa!', '2026-12-11')).toBe('viagem-a-floripa-2026-12-11.csv');
  });
});
