import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { AuthService } from '../../core/auth/auth.service';
import { VerifyEmailPage } from './verify-email-page';

describe('VerifyEmailPage', () => {
  let httpTesting: HttpTestingController;

  async function render(email = ALICE.email) {
    localStorage.clear();
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      imports: [VerifyEmailPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(VerifyEmailPage);
    fixture.componentRef.setInput('email', email);
    fixture.detectChanges();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  function typeCode(element: HTMLElement, code: string): void {
    const input = element.querySelector<HTMLInputElement>('input.code')!;
    input.value = code;
    input.dispatchEvent(new Event('input'));
  }

  afterEach(() => {
    httpTesting.verify();
    vi.useRealTimers();
  });

  it('confirms the email with the code, logs in and opens the groups', async () => {
    const { fixture, element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    expect(element.textContent).toContain(`We sent a 6-digit code to ${ALICE.email}.`);
    typeCode(element, '123456');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const request = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/verify-email`);
    expect(request.request.body).toEqual({ email: ALICE.email, code: '123456' });
    request.flush(sessionFor(ALICE));
    fixture.detectChanges();

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(true);
    expect(navigate).toHaveBeenCalledWith(['/groups']);
  });

  it('says when the code is wrong', async () => {
    const { fixture, element } = await render();

    typeCode(element, '000000');
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    httpTesting
      .expectOne(`${TEST_CONFIG.authApiUrl}/auth/verify-email`)
      .flush({ title: 'Invalid code' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();

    expect(element.querySelector('.form-error')!.textContent).toContain(
      'The code is wrong or has expired.',
    );
  });

  it('only lets a new code be sent after a minute', async () => {
    const { fixture, element } = await render();
    const resend = () =>
      [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.type === 'button')!;

    expect(resend().disabled).toBe(true);
    expect(resend().textContent).toContain('New code in 60s');

    vi.advanceTimersByTime(60_000);
    fixture.detectChanges();
    expect(resend().disabled).toBe(false);

    resend().click();
    const request = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/resend-verification`);
    expect(request.request.body).toEqual({ email: ALICE.email });
    request.flush(null);
    fixture.detectChanges();
    expect(resend().disabled).toBe(true);
  });
});
