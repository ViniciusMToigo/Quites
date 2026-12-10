import { getCurrencySymbol, getNumberOfCurrencyDigits } from '@angular/common';

/**
 * The currencies a group can use. Same list as Currencies.cs in the API, which has the final say.
 * Names come from the browser (Intl), so they follow the current language for free.
 */
export const CURRENCIES = [
  'BRL',
  'USD',
  'EUR',
  'GBP',
  'CAD',
  'AUD',
  'CHF',
  'ARS',
  'MXN',
  'COP',
  'PEN',
  'UYU',
  'CNY',
  'CLP',
  'PYG',
  'JPY',
  'KRW',
] as const;

export const DEFAULT_CURRENCY = 'BRL';

export interface CurrencyOption {
  code: string;
  label: string;
}

/** "BRL · Real brasileiro", in the given language, sorted as listed above. */
export function currencyOptions(locale: string): CurrencyOption[] {
  let names: Intl.DisplayNames | null = null;
  try {
    names = new Intl.DisplayNames([locale], { type: 'currency' });
  } catch {
    // Very old Web Views: fall back to the bare code.
  }
  return CURRENCIES.map((code) => {
    const name = names?.of(code);
    return { code, label: name && name !== code ? `${code} · ${name}` : code };
  });
}

/**
 * The symbol to show next to amounts: "R$", "US$", "€". The local symbol for the currency is used
 * when the language has no specific one (Spanish would otherwise print "BRL").
 */
export function currencySymbol(currency: string, locale: string): string {
  const wide = getCurrencySymbol(currency, 'wide', locale);
  return wide === currency ? getCurrencySymbol(currency, 'narrow', locale) : wide;
}

/** 2 for most currencies, 0 for those without cents (JPY, CLP…). */
export function currencyDigits(currency: string): number {
  return getNumberOfCurrencyDigits(currency);
}
