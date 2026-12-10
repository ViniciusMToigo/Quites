import { SplitMethod } from '../../core/models/api.models';

/** One member in the split form: whether they take part, and what was typed for them. */
export interface SplitRow {
  userId: string;
  included: boolean;
  /** The amount, percentage or number of shares typed for them (unused for an equal split). */
  value: number | null;
}

/** A message to show under the split, as a translation key and its parameters. */
export interface SplitProblem {
  key: string;
  params?: Record<string, number>;
}

export interface SplitPreview {
  /** What each person taking part owes, or null while the split can't be worked out yet. */
  amounts: Map<string, number> | null;
  /** Why the split can't be saved yet, or null when it's fine. */
  problem: SplitProblem | null;
}

/**
 * Works out each person's part the same way the API does (see Splitter in the domain), so the form
 * can show it while the user types: in the currency's smallest unit, leftover units going to the
 * largest fractions and, on ties, to the lowest user id.
 */
export function previewSplit(
  amount: number | null,
  method: SplitMethod,
  rows: SplitRow[],
  digits: number,
): SplitPreview {
  const included = rows
    .filter((row) => row.included)
    .sort((a, b) => compareIds(a.userId, b.userId));
  if (included.length === 0) {
    return { amounts: null, problem: { key: 'expenses.split.noneSelected' } };
  }

  const unitsPerWhole = 10 ** digits;
  const validAmount = amount !== null && Number.isFinite(amount) && amount > 0;
  const totalUnits = validAmount ? Math.round(amount * unitsPerWhole) : null;

  if (method === 'Equal') {
    if (totalUnits === null) {
      return { amounts: null, problem: null };
    }
    return {
      amounts: weighted(
        totalUnits,
        included.map((row) => ({ ...row, weight: 1 })),
        unitsPerWhole,
      ),
      problem: null,
    };
  }

  if (included.some((row) => row.value === null || !(row.value > 0))) {
    return { amounts: null, problem: { key: 'expenses.split.valueRequired' } };
  }

  // Amounts follow the currency (no cents for yen); percentages and shares allow two decimals.
  const valueDigits = method === 'Exact' ? digits : 2;
  if (included.some((row) => !hasAtMostDecimals(row.value!, valueDigits))) {
    return {
      amounts: null,
      problem: {
        key: valueDigits === 0 ? 'expenses.split.valueWhole' : 'expenses.split.valueDecimals',
      },
    };
  }

  // Values are compared in hundredths (cents, or hundredths of a percent or share) to avoid float drift.
  const hundredths = included.map((row) => ({ ...row, weight: Math.round(row.value! * 100) }));
  const sum = hundredths.reduce((total, row) => total + row.weight, 0);

  if (method === 'Exact') {
    const units = included.map((row) => Math.round(row.value! * unitsPerWhole));
    const unitsSum = units.reduce((total, value) => total + value, 0);
    if (totalUnits === null) {
      return { amounts: null, problem: null };
    }
    if (unitsSum !== totalUnits) {
      const difference = Math.abs(totalUnits - unitsSum) / unitsPerWhole;
      return {
        amounts: null,
        problem: {
          key: unitsSum < totalUnits ? 'expenses.split.exactMissing' : 'expenses.split.exactOver',
          params: { amount: difference },
        },
      };
    }
    return {
      amounts: new Map(included.map((row, i) => [row.userId, units[i] / unitsPerWhole])),
      problem: null,
    };
  }

  if (method === 'Percentage' && sum !== 10_000) {
    const difference = Math.abs(10_000 - sum) / 100;
    return {
      amounts: null,
      problem: {
        key: sum < 10_000 ? 'expenses.split.percentMissing' : 'expenses.split.percentOver',
        params: { value: difference },
      },
    };
  }

  if (totalUnits === null) {
    return { amounts: null, problem: null };
  }
  return { amounts: weighted(totalUnits, hundredths, unitsPerWhole), problem: null };
}

/** Largest remainder method, in whole units: exact integer arithmetic, like the API's decimals. */
function weighted(
  totalUnits: number,
  parts: { userId: string; weight: number }[],
  unitsPerWhole: number,
): Map<string, number> {
  const totalWeight = parts.reduce((total, part) => total + part.weight, 0);
  const units = parts.map((part) => Math.floor((totalUnits * part.weight) / totalWeight));
  const remainders = parts.map((part) => (totalUnits * part.weight) % totalWeight);
  let leftover = totalUnits - units.reduce((total, value) => total + value, 0);

  const byLargestRemainder = parts
    .map((_, index) => index)
    .sort((a, b) => remainders[b] - remainders[a] || a - b);
  for (const index of byLargestRemainder) {
    if (leftover === 0) {
      break;
    }
    units[index]++;
    leftover--;
  }

  return new Map(parts.map((part, i) => [part.userId, units[i] / unitsPerWhole]));
}

function hasAtMostDecimals(value: number, digits: number): boolean {
  const scaled = value * 10 ** digits;
  return Math.abs(scaled - Math.round(scaled)) < 1e-6;
}

/** Orders ids like the API (.NET compares GUIDs the same way as their lowercase text). */
function compareIds(a: string, b: string): number {
  const x = a.toLowerCase();
  const y = b.toLowerCase();
  return x < y ? -1 : x > y ? 1 : 0;
}
