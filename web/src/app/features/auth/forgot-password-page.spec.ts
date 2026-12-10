import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { ForgotPasswordPage } from './forgot-password-page';

describe('ForgotPasswordPage', () => {
  let httpTesting: HttpTestingController;

  async function render() {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [ForgotPasswordPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ForgotPasswordPage);
    fixture.componentRef.setInput('email', ALICE.email);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  function type(element: HTMLElement, selector: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  afterEach(() => httpTesting.verify());

  it('sends a code to the email, then sets the new password and logs in', async () => {
    const { fixture, element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    expect(element.querySelector<HTMLInputElement>('input[type=email]')!.value).toBe(ALICE.email);
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const forgot = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/forgot-password`);
    expect(forgot.request.body).toEqual({ email: ALICE.email });
    expect(forgot.request.headers.get('Accept-Language')).toBeTruthy();
    forgot.flush(null);
    await fixture.whenStable();

    expect(element.textContent).toContain(`If ${ALICE.email} has an account`);
    type(element, 'input.code', '654321');
    type(element, 'input[type=password]', 'N3wPassword');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const reset = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/reset-password`);
    expect(reset.request.body).toEqual({
      email: ALICE.email,
      code: '654321',
      newPassword: 'N3wPassword',
    });
    reset.flush(sessionFor(ALICE));
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(['/groups']);
  });

  it('does not send a weak new password', async () => {
    const { fixture, element } = await render();

    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/forgot-password`).flush(null);
    await fixture.whenStable();
    type(element, 'input.code', '654321');
    type(element, 'input[type=password]', 'weak');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    fixture.detectChanges();

    httpTesting.expectNone(`${TEST_CONFIG.authApiUrl}/auth/reset-password`);
    expect(element.textContent).toContain('Use 8+ characters');
  });
});
