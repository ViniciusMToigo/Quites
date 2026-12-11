import { categoryOf } from '../../core/categories/categories';
import { Expense, User } from '../../core/models/api.models';

export interface CsvOptions {
  /** e.g. "pt-BR": sets the separator and decimal mark the local spreadsheet apps expect. */
  locale: string;
  currency: string;
  /** Translates a key (with parameters), in the app's current language. */
  t: (key: string, params?: Record<string, unknown>) => string;
  /** Name for people who left the group but are still in old expenses. */
  formerMember: string;
}

/**
 * The group's expenses as CSV: one line per expense, with its category and each person's share.
 * In languages that write "1.234,56" (Portuguese, Spanish), fields are separated by ";" and numbers use
 * a decimal comma, so Excel opens it in columns; in English, "," and a decimal point. Starts with a
 * byte order mark so Excel reads the accents as UTF-8.
 */
export function expensesCsv(expenses: Expense[], members: User[], options: CsvOptions): string {
  const commaDecimals = !options.locale.startsWith('en');
  const separator = commaDecimals ? ';' : ',';
  const names = new Map(members.map((member) => [member.id, member.name]));
  const nameOf = (id: string) => names.get(id) ?? options.formerMember;

  // Everyone with a share somewhere: current members first, then people who left.
  const people = [...members.map((member) => member.id)];
  for (const expense of expenses) {
    for (const share of expense.shares) {
      if (!people.includes(share.userId)) people.push(share.userId);
    }
  }

  const number = (value: number) => {
    const text = value.toFixed(2);
    return commaDecimals ? text.replace('.', ',') : text;
  };
  const date = (iso: string) => `${iso.slice(8, 10)}/${iso.slice(5, 7)}/${iso.slice(0, 4)}`;

  const header = [
    options.t('csv.date'),
    options.t('csv.description'),
    options.t('csv.category'),
    options.t('csv.amount'),
    options.t('csv.currency'),
    options.t('csv.paidBy'),
    ...people.map((id) => options.t('csv.share', { name: nameOf(id) })),
  ];
  const rows = [...expenses]
    .sort((a, b) => a.date.localeCompare(b.date))
    .map((expense) => [
      date(expense.date),
      expense.description,
      options.t(`categories.${categoryOf(expense)}`),
      number(expense.amount),
      options.currency,
      nameOf(expense.paidByUserId),
      ...people.map((id) => {
        const share = expense.shares.find((s) => s.userId === id);
        return share ? number(share.amount) : '';
      }),
    ]);

  return (
    '﻿' +
    [header, ...rows]
      .map((row) => row.map((cell) => quote(cell, separator)).join(separator))
      .join('\r\n') +
    '\r\n'
  );
}

/** Quotes a cell when it holds the separator, quotes or line breaks (doubling inner quotes). */
function quote(cell: string, separator: string): string {
  // A leading = + - @ would make spreadsheets run it as a formula.
  const safe = /^[=+\-@]/.test(cell) && !/^-?\d/.test(cell) ? `'${cell}` : cell;
  return safe.includes(separator) || /["\r\n]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe;
}

/** "Trip to Floripa" becomes "trip-to-floripa-2026-12-11.csv". */
export function csvFileName(groupName: string, today: string): string {
  const slug = groupName
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
  return `${slug || 'quites'}-${today}.csv`;
}
