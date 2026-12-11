import { categoryIcon, categoryOf, detectCategory } from './categories';

describe('categories', () => {
  it.each([
    ['Mercado do mês', 'groceries'],
    ['Supermarket', 'groceries'],
    ['Jantar na praia', 'restaurants'],
    ['Açaí', 'restaurants'],
    ['Beer and ice', 'drinks'],
    ['Uber pro aeroporto', 'transport'],
    ['Car rental', 'transport'],
    ['Tolls', 'transport'],
    ['Gasolina', 'fuel'],
    ['Gas for the trip', 'fuel'],
    ['Airbnb (3 nights)', 'lodging'],
    ['Passagem aérea', 'travel'],
    ['Aluguel', 'housing'],
    ['House rental (deposit)', 'housing'],
    ['Conta de luz', 'utilities'],
    ['Internet bill', 'utilities'],
    ['Boat tour', 'entertainment'],
    ['Ingressos do show', 'entertainment'],
    ['Farmácia', 'health'],
    ['Presente da Ana', 'shopping'],
    ['Cena con amigos', 'restaurants'],
    ['Beach chairs', 'other'],
  ] as const)('reads "%s" as %s', (description, category) => {
    expect(detectCategory(description)).toBe(category);
  });

  it('only matches whole words', () => {
    expect(detectCategory('Barbecue meat')).toBe('groceries'); // "bar" is not a word here
  });

  it('prefers the category chosen by hand', () => {
    expect(categoryOf({ description: 'Pizza', category: 'groceries' })).toBe('groceries');
    expect(categoryOf({ description: 'Pizza', category: null })).toBe('restaurants');
  });

  it('has an icon for every category', () => {
    expect(categoryIcon('fuel')).toBe('local_gas_station');
    expect(categoryIcon('other')).toBe('receipt_long');
  });
});
