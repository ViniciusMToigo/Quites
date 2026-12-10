import { TestBed } from '@angular/core/testing';
import { TranslocoService } from '@jsverse/transloco';
import { LanguageService, detectLanguage } from './language';
import { MoneyPipe } from './money.pipe';

describe('detectLanguage', () => {
  it('prefers the saved choice', () => {
    expect(detectLanguage('es', ['pt-BR'])).toBe('es');
  });

  it('otherwise uses the first supported device language', () => {
    expect(detectLanguage(null, ['fr-FR', 'pt-PT', 'en-US'])).toBe('pt-BR');
    expect(detectLanguage(null, ['es-AR'])).toBe('es');
    expect(detectLanguage('klingon', ['en-GB'])).toBe('en');
  });

  it('falls back to English', () => {
    expect(detectLanguage(null, ['de-DE'])).toBe('en');
    expect(detectLanguage(null, [])).toBe('en');
  });
});

describe('LanguageService', () => {
  afterEach(() => localStorage.clear());

  it('switches texts and number formats, and remembers the choice', () => {
    const language = TestBed.inject(LanguageService);
    const transloco = TestBed.inject(TranslocoService);
    const money = TestBed.runInInjectionContext(() => new MoneyPipe());

    expect(language.translate('app.logout')).toBe('Log out');
    expect(money.transform(1234.5, 'BRL')).toBe('R$1,234.50');

    language.use('pt-BR');

    expect(transloco.getActiveLang()).toBe('pt-BR');
    expect(language.translate('app.logout')).toBe('Sair');
    expect(money.transform(1234.5, 'BRL')).toBe('R$\u00a01.234,50');
    expect(money.transform(1234.5, 'USD')).toBe('US$\u00a01.234,50');
    expect(money.transform(1234.5, 'JPY')).toBe('JP¥\u00a01.235');
    expect(document.documentElement.lang).toBe('pt-BR');
    expect(localStorage.getItem('quites.language')).toBe('pt-BR');
  });
});
