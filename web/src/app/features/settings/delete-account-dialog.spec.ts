import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { AuthService } from '../../core/auth/auth.service';
import { APP_CONFIG } from '../../core/config/app-config';
import { DeleteAccountDialog } from './delete-account-dialog';

describe('DeleteAccountDialog', () => {
  let httpTesting: HttpTestingController;
  const close = vi.fn();
  const url = `${TEST_CONFIG.authApiUrl}/auth/delete-account`;

  async function render() {
    localStorage.setItem('quites.session', JSON.stringify(sessionFor(ALICE)));
    TestBed.configureTestingModule({
      imports: [DeleteAccountDialog],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
        { provide: MatDialogRef, useValue: { close } },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(DeleteAccountDialog);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const input = element.querySelector<HTMLInputElement>('input')!;
    input.value = 'Passw0rd!';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    return { fixture, element };
  }

  afterEach(() => {
    httpTesting.verify();
    localStorage.clear();
    close.mockReset();
  });

  it('deletes the account with the password and ends the session', async () => {
    await render();

    const request = httpTesting.expectOne(url);
    expect(request.request.body).toEqual({ password: 'Passw0rd!' });
    request.flush(null, { status: 204, statusText: 'No Content' });

    expect(close).toHaveBeenCalledWith(true);
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
  });

  it('says when the password is wrong and keeps the session', async () => {
    const { fixture, element } = await render();

    httpTesting
      .expectOne(url)
      .flush(
        { status: 400, errors: { password: ['The password is wrong.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(element.textContent).toContain('Wrong password.');
    expect(close).not.toHaveBeenCalled();
    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(true);
  });
});
