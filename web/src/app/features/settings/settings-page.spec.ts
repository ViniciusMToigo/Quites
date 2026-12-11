import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ALICE, TEST_CONFIG, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { AuthService } from '../../core/auth/auth.service';
import { User } from '../../core/models/api.models';
import { DeleteAccountDialog } from './delete-account-dialog';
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
  it('shows the Pix key and removes it', async () => {
    const { fixture, element } = await render({ ...ALICE, pixKey: '52998224725' });

    expect(element.textContent).toContain('CPF · 529.982.247-25');
    element.querySelector<HTMLButtonElement>('.remove-pix')!.click();
    const request = httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/auth/me/pix-key`);
    expect(request.request.body).toEqual({ pixKey: null });
    request.flush({ ...ALICE, pixKey: null });
    await fixture.whenStable();

    expect(element.querySelector('.add-pix')).not.toBeNull();
  });

  it('deletes the account and goes to the login page', async () => {
    const { element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open').mockReturnValue({
      afterClosed: () => of(true),
    } as never);

    element.querySelector<HTMLButtonElement>('.delete-account')!.click();

    expect(open.mock.calls[0][0]).toBe(DeleteAccountDialog);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });

  it('does not offer deleting a demo account', async () => {
    const { element } = await render({ ...ALICE, isDemo: true });

    expect(element.querySelector('.delete-account')).toBeNull();
  });

  it('uploads a new profile photo and keeps the session up to date', async () => {
    const { fixture, element } = await render();
    const file = new File(['x'], 'me.png', { type: 'image/png' });
    const input = element.querySelector<HTMLInputElement>('.photo input[type=file]')!;
    Object.defineProperty(input, 'files', { value: [file] });

    input.dispatchEvent(new Event('change'));
    await new Promise((resolve) => setTimeout(resolve)); // the photo is shrunk first
    httpTesting
      .expectOne({ method: 'PUT', url: `${TEST_CONFIG.apiUrl}/me/photo` })
      .flush({ ...ALICE, photoId: 'p1' });
    await fixture.whenStable();

    expect(TestBed.inject(AuthService).currentUser()?.photoId).toBe('p1');
    httpTesting.match(() => true).forEach((request) => request.flush(new Blob()));
  });

  it('does not offer photos to demo people', async () => {
    const { element } = await render({ ...ALICE, isDemo: true });

    expect(element.querySelector('.change-photo')).toBeNull();
  });
});
