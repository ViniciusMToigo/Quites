import { TestBed } from '@angular/core/testing';
import { provideI18n } from '../app/core/i18n/language';

// Every test runs in English with the real texts, so specs can assert what the user reads.
beforeEach(() => {
  TestBed.configureTestingModule({ providers: [provideI18n('en')] });
});
