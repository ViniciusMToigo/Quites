import { registerLocaleData } from '@angular/common';
import localeEs from '@angular/common/locales/es';
import localePt from '@angular/common/locales/pt';
import {
  DOCUMENT,
  EnvironmentProviders,
  Injectable,
  inject,
  isDevMode,
  makeEnvironmentProviders,
  provideAppInitializer,
  signal,
} from '@angular/core';
import { TranslocoLoader, TranslocoService, provideTransloco } from '@jsverse/transloco';
import { Observable, of } from 'rxjs';
import { Translation, en } from './en';
import { es } from './es';
import { ptBR } from './pt-BR';

/** The languages the user can pick, each labelled in its own language. */
export const LANGUAGES = [
  { code: 'pt-BR', label: 'Português' },
  { code: 'en', label: 'English' },
  { code: 'es', label: 'Español' },
] as const;

export type Language = (typeof LANGUAGES)[number]['code'];

const TRANSLATIONS: Record<Language, Translation> = { en, 'pt-BR': ptBR, es };
const STORAGE_KEY = 'quites.language';

/**
 * The user's saved choice if there is one, otherwise the first device language we support,
 * otherwise English.
 */
export function detectLanguage(saved: string | null, deviceLanguages: readonly string[]): Language {
  if (LANGUAGES.some((language) => language.code === saved)) {
    return saved as Language;
  }
  for (const tag of deviceLanguages.map((language) => language.toLowerCase())) {
    if (tag.startsWith('pt')) return 'pt-BR';
    if (tag.startsWith('es')) return 'es';
    if (tag.startsWith('en')) return 'en';
  }
  return 'en';
}

/** The texts ship inside the app bundle: no request, and they work offline in the mobile app. */
class BundledTranslationLoader implements TranslocoLoader {
  getTranslation(language: string): Observable<Translation> {
    return of(TRANSLATIONS[language as Language] ?? en);
  }
}

/**
 * The current language. Changing it updates every text, date and amount on screen right away,
 * without reloading, and remembers the choice on this device.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly transloco = inject(TranslocoService);
  private readonly document = inject(DOCUMENT);
  private readonly current = signal<Language>('en');

  readonly language = this.current.asReadonly();

  /** The language codes double as locale ids for Angular's date and number formatting. */
  readonly locale = this.current.asReadonly();

  use(language: Language, remember = true): void {
    this.current.set(language);
    // The texts are bundled, so loading is synchronous: code can translate right after this call.
    this.transloco.load(language).subscribe();
    this.transloco.setActiveLang(language);
    this.document.documentElement.lang = language;
    if (remember) {
      try {
        localStorage.setItem(STORAGE_KEY, language);
      } catch {
        // Storage can be unavailable (private mode); the choice then lasts for this visit only.
      }
    }
  }

  /** For texts built in code (snack bars, dialogs). Templates use the `transloco` pipe. */
  translate(key: string, params?: Record<string, unknown>): string {
    return this.transloco.translate(key, params);
  }
}

function savedLanguage(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY);
  } catch {
    return null;
  }
}

/**
 * Transloco with the bundled texts. The starting language is `initial` when given (tests),
 * otherwise the saved choice or the device language.
 */
export function provideI18n(initial?: Language): EnvironmentProviders {
  registerLocaleData(localePt, 'pt-BR');
  registerLocaleData(localeEs, 'es');

  return makeEnvironmentProviders([
    provideTransloco({
      config: {
        availableLangs: LANGUAGES.map((language) => language.code),
        defaultLang: 'en',
        fallbackLang: 'en',
        reRenderOnLangChange: true,
        prodMode: !isDevMode(),
        missingHandler: { useFallbackTranslation: true },
      },
      loader: BundledTranslationLoader,
    }),
    provideAppInitializer(() => {
      const navigatorLanguages = inject(DOCUMENT).defaultView?.navigator.languages ?? [];
      // English is the fallback for any missing text, so it is always loaded.
      inject(TranslocoService).load('en').subscribe();
      inject(LanguageService).use(
        initial ?? detectLanguage(savedLanguage(), navigatorLanguages),
        false,
      );
    }),
  ]);
}
