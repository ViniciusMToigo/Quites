import { Expense, ExpenseCategory } from '../models/api.models';

/** Every category with its Material Symbols icon, in the order they are offered. */
export const CATEGORIES: readonly { code: ExpenseCategory; icon: string }[] = [
  { code: 'groceries', icon: 'shopping_cart' },
  { code: 'restaurants', icon: 'restaurant' },
  { code: 'drinks', icon: 'local_bar' },
  { code: 'transport', icon: 'directions_car' },
  { code: 'fuel', icon: 'local_gas_station' },
  { code: 'lodging', icon: 'hotel' },
  { code: 'travel', icon: 'flight' },
  { code: 'housing', icon: 'home' },
  { code: 'utilities', icon: 'bolt' },
  { code: 'entertainment', icon: 'celebration' },
  { code: 'shopping', icon: 'shopping_bag' },
  { code: 'health', icon: 'medical_services' },
  { code: 'other', icon: 'receipt_long' },
];

const ICONS = new Map(CATEGORIES.map((category) => [category.code, category.icon]));

export function categoryIcon(code: ExpenseCategory): string {
  return ICONS.get(code) ?? 'receipt_long';
}

/**
 * Words that give a category away, in Portuguese, English and Spanish, without accents. Checked in
 * this order, so the more specific ones win: "car rental" is transport before "rental" could be a
 * house, "gas for the trip" is fuel before "gas" is a bill.
 */
// prettier-ignore
const KEYWORDS: readonly [ExpenseCategory, readonly string[]][] = [
  [
    'travel',
    ['passagem', 'passagens', 'voo', 'aereo', 'aerea', 'flight', 'airline', 'airfare', 'vuelo', 'pasaje'],
  ],
  [
    'fuel',
    [
      'gasolina', 'combustivel', 'etanol', 'diesel', 'posto', 'abastecer', 'fuel', 'petrol',
      'gas for', 'gas refill', 'gas station', 'refuel', 'nafta', 'combustible',
    ],
  ],
  [
    'transport',
    [
      'uber', '99pop', 'taxi', 'onibus', 'metro', 'trem', 'estacionamento', 'pedagio', 'aluguel de carro',
      'carro', 'car rental', 'bike', 'bicicleta', 'parking', 'toll', 'bus', 'train', 'subway', 'cab',
      'transfer', 'ferry', 'balsa', 'colectivo', 'estacionamiento', 'peaje', 'alquiler de auto',
      'transporte', 'transport',
    ],
  ],
  [
    'lodging',
    [
      'hotel', 'airbnb', 'pousada', 'hostel', 'hospedagem', 'diaria', 'diarias', 'noites', 'nights',
      'booking', 'alojamiento', 'hospedaje', 'motel',
    ],
  ],
  [
    'housing',
    [
      'aluguel', 'condominio', 'iptu', 'faxina', 'diarista', 'limpeza', 'house rental', 'rent',
      'mortgage', 'cleaning', 'alquiler', 'expensas', 'limpieza',
    ],
  ],
  [
    'utilities',
    [
      'luz', 'energia', 'eletricidade', 'agua', 'internet', 'wifi', 'gas', 'telefone', 'conta de',
      'electricity', 'water', 'power', 'phone', 'bill', 'utilities', 'factura', 'cuenta de',
    ],
  ],
  [
    'health',
    [
      'farmacia', 'remedio', 'medico', 'consulta', 'hospital', 'dentista', 'exame', 'protetor solar',
      'pharmacy', 'medicine', 'doctor', 'dentist', 'sunscreen', 'medicamento', 'salud',
    ],
  ],
  [
    'drinks',
    [
      'bar', 'cerveja', 'chopp', 'bebida', 'bebidas', 'vinho', 'drink', 'drinks', 'beer', 'wine',
      'cocktail', 'balada', 'boteco', 'pub', 'cerveza', 'vino', 'copas',
    ],
  ],
  [
    'groceries',
    [
      'mercado', 'supermercado', 'feira', 'hortifruti', 'acougue', 'padaria', 'compras do mes', 'carne',
      'carvao', 'lenha', 'frutas', 'grocery', 'groceries', 'supermarket', 'market', 'bakery', 'meat',
      'charcoal', 'firewood', 'fruit', 'supplies', 'verduleria', 'almacen', 'carniceria', 'panaderia',
    ],
  ],
  [
    'restaurants',
    [
      'restaurante', 'jantar', 'almoco', 'cafe', 'lanche', 'pizza', 'hamburguer', 'sushi', 'churrasco',
      'ifood', 'delivery', 'rodizio', 'acai', 'sorvete', 'dinner', 'lunch', 'breakfast', 'brunch',
      'restaurant', 'burger', 'snack', 'snacks', 'ice cream', 'food', 'comida', 'cena', 'almuerzo',
      'desayuno', 'helado',
    ],
  ],
  [
    'entertainment',
    [
      'cinema', 'show', 'ingresso', 'ingressos', 'teatro', 'museu', 'parque', 'passeio', 'tour', 'festa',
      'netflix', 'spotify', 'jogo', 'jogos', 'movie', 'movies', 'concert', 'ticket', 'tickets', 'museum',
      'park', 'party', 'game', 'games', 'kayak', 'caiaque', 'cine', 'entradas', 'fiesta',
    ],
  ],
  [
    'shopping',
    [
      'roupa', 'roupas', 'loja', 'presente', 'shopping', 'sapato', 'clothes', 'gift', 'store', 'shoes',
      'gear', 'ropa', 'regalo', 'tienda',
    ],
  ],
];

/** Lower case, no accents, anything else turned into single spaces: "Açaí!" becomes "acai". */
function plain(text: string): string {
  return ` ${text
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, ' ')
    .trim()} `;
}

/** The category a description suggests ("Uber to the airport" is transport), or 'other'. */
export function detectCategory(description: string): ExpenseCategory {
  const text = plain(description);
  for (const [category, words] of KEYWORDS) {
    // Plurals too: "tolls" matches "toll".
    if (words.some((word) => text.includes(` ${word} `) || text.includes(` ${word}s `))) {
      return category;
    }
  }
  return 'other';
}

/** The category chosen by hand, or else the one the description suggests. */
export function categoryOf(expense: Pick<Expense, 'category' | 'description'>): ExpenseCategory {
  return expense.category ?? detectCategory(expense.description);
}
