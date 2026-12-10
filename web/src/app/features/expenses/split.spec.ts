import { previewSplit, SplitRow } from './split';

const rows = (...entries: [string, boolean, number | null][]): SplitRow[] =>
  entries.map(([userId, included, value]) => ({ userId, included, value }));

describe('previewSplit', () => {
  it('splits equally among the people taking part, leftover cents to the lowest id', () => {
    const preview = previewSplit(
      100,
      'Equal',
      rows(['c', true, null], ['a', true, null], ['b', true, null], ['d', false, null]),
      2,
    );

    expect(preview.problem).toBeNull();
    expect([...preview.amounts!]).toEqual([
      ['a', 33.34],
      ['b', 33.33],
      ['c', 33.33],
    ]);
  });

  it('asks to choose someone when nobody takes part', () => {
    expect(previewSplit(100, 'Equal', rows(['a', false, null]), 2).problem).toEqual({
      key: 'expenses.split.noneSelected',
    });
  });

  it('keeps exact amounts that add up to the total', () => {
    const preview = previewSplit(100, 'Exact', rows(['a', true, 40], ['b', true, 60]), 2);

    expect([...preview.amounts!]).toEqual([
      ['a', 40],
      ['b', 60],
    ]);
  });

  it('says how much is missing or over for exact amounts', () => {
    expect(previewSplit(100, 'Exact', rows(['a', true, 40], ['b', true, 50.5]), 2).problem).toEqual(
      {
        key: 'expenses.split.exactMissing',
        params: { amount: 9.5 },
      },
    );
    expect(previewSplit(100, 'Exact', rows(['a', true, 40], ['b', true, 70]), 2).problem).toEqual({
      key: 'expenses.split.exactOver',
      params: { amount: 10 },
    });
  });

  it('splits by percentage like the API, the leftover cent to the largest fraction', () => {
    const preview = previewSplit(
      10,
      'Percentage',
      rows(['a', true, 33.33], ['b', true, 33.33], ['c', true, 33.34]),
      2,
    );

    expect([...preview.amounts!]).toEqual([
      ['a', 3.33],
      ['b', 3.33],
      ['c', 3.34],
    ]);
  });

  it('says how many percent are missing or over', () => {
    expect(
      previewSplit(100, 'Percentage', rows(['a', true, 50], ['b', true, 30]), 2).problem,
    ).toEqual({
      key: 'expenses.split.percentMissing',
      params: { value: 20 },
    });
    expect(
      previewSplit(100, 'Percentage', rows(['a', true, 50], ['b', true, 60.5]), 2).problem,
    ).toEqual({
      key: 'expenses.split.percentOver',
      params: { value: 10.5 },
    });
  });

  it('splits by shares, in whole units for currencies without cents', () => {
    expect([
      ...previewSplit(90, 'Shares', rows(['a', true, 2], ['b', true, 1]), 2).amounts!,
    ]).toEqual([
      ['a', 60],
      ['b', 30],
    ]);
    expect([
      ...previewSplit(1000, 'Shares', rows(['a', true, 1], ['b', true, 1], ['c', true, 1]), 0)
        .amounts!,
    ]).toEqual([
      ['a', 334],
      ['b', 333],
      ['c', 333],
    ]);
  });

  it('needs a positive value for everyone taking part, except in an equal split', () => {
    expect(previewSplit(100, 'Shares', rows(['a', true, 1], ['b', true, null]), 2).problem).toEqual(
      {
        key: 'expenses.split.valueRequired',
      },
    );
    expect(
      previewSplit(100, 'Shares', rows(['a', true, 1], ['b', false, null]), 2).problem,
    ).toBeNull();
  });

  it('follows the currency for exact amounts and allows two decimals for shares', () => {
    expect(
      previewSplit(1000, 'Exact', rows(['a', true, 500.5], ['b', true, 499.5]), 0).problem,
    ).toEqual({
      key: 'expenses.split.valueWhole',
    });
    expect(
      previewSplit(100, 'Shares', rows(['a', true, 1.255], ['b', true, 1]), 2).problem,
    ).toEqual({
      key: 'expenses.split.valueDecimals',
    });
  });

  it('shows no amounts while the total is missing', () => {
    expect(previewSplit(null, 'Equal', rows(['a', true, null]), 2)).toEqual({
      amounts: null,
      problem: null,
    });
  });
});
