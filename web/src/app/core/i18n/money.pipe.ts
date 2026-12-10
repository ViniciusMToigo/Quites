import { formatCurrency, getCurrencySymbol } from '@angular/common';
import { Pipe, PipeTransform, inject } from '@angular/core';
import { LanguageService } from './language';

/** Every amount is in Brazilian reais for now. Groups will get their own currency later. */
export const CURRENCY = 'BRL';

/**
 * Formats an amount in the current language: R$ 1.234,56 in Portuguese, R$1,234.56 in English.
 * The narrow symbol keeps "R$" in every language (Spanish would otherwise print "BRL").
 */
@Pipe({ name: 'money', pure: false })
export class MoneyPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(amount: number, currency = CURRENCY): string {
    const locale = this.language.locale();
    return formatCurrency(amount, locale, getCurrencySymbol(currency, 'narrow', locale), currency);
  }
}
