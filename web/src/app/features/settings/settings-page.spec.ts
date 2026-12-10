import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { AuthService } from '../../core/auth/auth.service';
import { User } from '../../core/models/api.models';
import { SettingsPage } from './settings-page';

describe('SettingsPage', () => {
  let httpTesting: HttpTestingController;

  async function render(user: User = ALICE) {
    localStorage.setItem('quites.session', JSON.stringify(sessionFor(user)));
    TestBed.configureTestingModule({
      imports: [SettingsPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(SettingsPage);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => {
    httpTesting.verify();
    localStorage.clear();
    document.documentElement.style.colorScheme = '';
  });

  it('renames the user and keeps the session up to date', async () => {
    const { fixture, element } = await render();
    const input = element.querySelector<HTMLInputElement>('.name-form input')!;
    expect(input.value).toBe('Alice');

    input.value = 'Alice Smith';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('.name-form button[type=submit]')!.click();
    const request = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/me`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ name: 'Alice Smith' });
    request.flush({ ...ALICE, name: 'Alice Smith' });
    await fixture.whenStable();

    expect(TestBed.inject(AuthService).currentUser()?.name).toBe('Alice Smith');
  });

  it('switches to dark mode', async () => {
    const { fixture, element } = await render();

    const dark = [...element.querySelectorAll<HTMLInputElement>('input[type=radio]')].find(
      (radio) => radio.value === 'dark',
    )!;
    dark.click();
    await fixture.whenStable();

    expect(document.documentElement.style.colorScheme).toBe('dark');
  });

  it('offers changing the password', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Change password');
  });

  it('does not offer it to demo people, who have no password', async () => {
    const { element } = await render({ ...ALICE, isDemo: true });

    expect(element.textContent).not.toContain('Change password');
  });

  it('logs out', async () => {
    const { element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    element.querySelector<HTMLButtonElement>('.logout')!.click();

    expect(TestBed.inject(AuthService).isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
