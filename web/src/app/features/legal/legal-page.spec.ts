import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LanguageService } from '../../core/i18n/language';
import { LegalPage } from './legal-page';

describe('LegalPage', () => {
  async function render(page: 'privacy' | 'delete-account', language = 'en') {
    TestBed.configureTestingModule({ imports: [LegalPage], providers: [provideRouter([])] });
    TestBed.inject(LanguageService).use(language as never);
    const fixture = TestBed.createComponent(LegalPage);
    fixture.componentRef.setInput('page', page);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the privacy policy, with the contact e-mail', async () => {
    const element = await render('privacy');

    expect(element.querySelector('h1')!.textContent).toBe('Privacy policy');
    expect(element.textContent).toContain('quites.app@gmail.com');
  });

  it('explains how to delete the account, in the app language, naming the app', async () => {
    const element = await render('delete-account', 'pt-BR');

    expect(element.querySelector('h1')!.textContent).toBe('Excluir sua conta do Quites');
    expect(element.textContent).toContain('Excluir conta');
  });
});
