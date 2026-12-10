import { formatCurrency } from '@angular/common';
import { Pipe, PipeTransform, inject } from '@angular/core';
import { DEFAULT_CURRENCY, currencySymbol } from './currencies';
import { LanguageService } from './language';

/**
 * Formats an amount in a group's currency, in the current language: R$ 1.234,56 in Portuguese,
 * R$1,234.56 in English, ¥1,235 for yen (no cents).
 */
@Pipe({ name: 'money', pure: false })
export class MoneyPipe implements PipeTransform {
  private readonly language = inject(LanguageService);

  transform(amount: number, currency: string | null | undefined): string {
    const locale = this.language.locale();
    // An API older than currencies doesn't send one: show reais, as everything was then.
    currency ||= DEFAULT_CURRENCY;
    return formatCurrency(amount, locale, currencySymbol(currency, locale), currency);
  }
}
