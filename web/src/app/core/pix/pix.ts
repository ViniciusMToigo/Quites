/**
 * Pix (Brazil's instant payments): the kinds of key, how each is typed and stored, and the "Pix copia e
 * cola" payment code (the Central Bank's BR Code) that bank apps read from a QR code or the clipboard.
 */

export type PixKeyType = 'cpf' | 'cnpj' | 'phone' | 'email' | 'random';

export const PIX_KEY_TYPES: readonly PixKeyType[] = ['cpf', 'cnpj', 'phone', 'email', 'random'];

/** The longest key a payment code accepts (an e-mail). Same limit as the API. */
export const PIX_KEY_MAX_LENGTH = 77;

const RANDOM_KEY = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
const EMAIL = /^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}$/;
const PHONE = /^\+55\d{10,11}$/;

/**
 * Turns what the person typed into the stored form (the one the API accepts): digits only for CPF and
 * CNPJ, "+55" and digits for a phone, lower case for e-mail and random keys. Null if it isn't a valid
 * key of that kind.
 */
export function normalizePixKey(type: PixKeyType, typed: string): string | null {
  const text = typed.trim();
  const digits = text.replace(/\D/g, '');
  let key: string;

  switch (type) {
    case 'cpf':
    case 'cnpj':
      key = digits;
      break;
    case 'phone':
      // "(11) 98765-4321" or "+55 11 98765-4321": 10 or 11 digits after the country code.
      key = text.startsWith('+') || digits.length > 11 ? `+${digits}` : `+55${digits}`;
      break;
    case 'email':
    case 'random':
      key = text.toLowerCase();
      break;
  }

  return isValidPixKey(key) && pixKeyType(key) === type ? key : null;
}

/** Same rules as the API: a CPF or CNPJ with valid check digits, a +55 phone, an e-mail or a random key. */
export function isValidPixKey(key: string): boolean {
  if (!key || key.length > PIX_KEY_MAX_LENGTH) {
    return false;
  }
  if (/^\d+$/.test(key)) {
    return key.length === 11 ? isValidCpf(key) : key.length === 14 && isValidCnpj(key);
  }
  return PHONE.test(key) || RANDOM_KEY.test(key) || EMAIL.test(key);
}

/** The kind of a stored (normalized) key. */
export function pixKeyType(key: string): PixKeyType {
  if (key.startsWith('+')) return 'phone';
  if (key.includes('@')) return 'email';
  if (RANDOM_KEY.test(key)) return 'random';
  return key.length === 14 ? 'cnpj' : 'cpf';
}

/** A stored key the way people write it: "529.982.247-25", "+55 (11) 98765-4321"… */
export function formatPixKey(key: string): string {
  switch (pixKeyType(key)) {
    case 'cpf':
      return key.replace(/^(\d{3})(\d{3})(\d{3})(\d{2})$/, '$1.$2.$3-$4');
    case 'cnpj':
      return key.replace(/^(\d{2})(\d{3})(\d{3})(\d{4})(\d{2})$/, '$1.$2.$3/$4-$5');
    case 'phone':
      return key.replace(/^\+55(\d{2})(\d{4,5})(\d{4})$/, '+55 ($1) $2-$3');
    default:
      return key;
  }
}

export interface PixPayment {
  /** A stored (normalized) key. */
  key: string;
  /** Who receives: shown by the bank app before the person confirms. */
  name: string;
  /** In reais. */
  amount: number;
}

/**
 * The "Pix copia e cola" code of a one-off payment of a fixed amount (a static BR Code). Pasted into, or
 * scanned by, any bank app, it opens the payment ready to confirm.
 */
export function pixPaymentCode({ key, name, amount }: PixPayment): string {
  const account = field('00', 'br.gov.bcb.pix') + field('01', key);
  const payload =
    field('00', '01') +
    field('26', account) +
    field('52', '0000') + // no merchant category
    field('53', '986') + // Brazilian real
    field('54', amount.toFixed(2)) +
    field('58', 'BR') +
    field('59', plainText(name, 25) || 'QUITES') +
    // Required by the format but not used to route the payment, and we don't know people's city.
    field('60', 'BRASIL') +
    field('62', field('05', '***')) + // no transaction id
    '6304';

  return payload + crc16(payload);
}

/** An EMV field: id, length in two digits, value. */
function field(id: string, value: string): string {
  return id + value.length.toString().padStart(2, '0') + value;
}

/** Upper-case ASCII letters, digits and spaces only (no accents), at most maxLength characters. */
function plainText(text: string, maxLength: number): string {
  return text
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/[^A-Za-z0-9 ]/g, '')
    .replace(/\s+/g, ' ')
    .trim()
    .toUpperCase()
    .slice(0, maxLength)
    .trim();
}

/** CRC-16/CCITT-FALSE as 4 upper-case hex digits: the payment code's checksum. */
export function crc16(text: string): string {
  let crc = 0xffff;
  for (const byte of new TextEncoder().encode(text)) {
    crc ^= byte << 8;
    for (let bit = 0; bit < 8; bit++) {
      crc = crc & 0x8000 ? ((crc << 1) ^ 0x1021) & 0xffff : (crc << 1) & 0xffff;
    }
  }
  return crc.toString(16).toUpperCase().padStart(4, '0');
}

function isValidCpf(cpf: string): boolean {
  if (/^(\d)\1+$/.test(cpf)) return false;
  return (
    checkDigit(cpf.slice(0, 9), [10, 9, 8, 7, 6, 5, 4, 3, 2]) === +cpf[9] &&
    checkDigit(cpf.slice(0, 10), [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]) === +cpf[10]
  );
}

function isValidCnpj(cnpj: string): boolean {
  if (/^(\d)\1+$/.test(cnpj)) return false;
  return (
    checkDigit(cnpj.slice(0, 12), [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === +cnpj[12] &&
    checkDigit(cnpj.slice(0, 13), [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) === +cnpj[13]
  );
}

function checkDigit(digits: string, weights: number[]): number {
  const sum = [...digits].reduce((total, digit, i) => total + +digit * weights[i], 0);
  const rest = sum % 11;
  return rest < 2 ? 0 : 11 - rest;
}
