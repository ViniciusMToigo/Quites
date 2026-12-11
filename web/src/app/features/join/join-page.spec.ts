import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ALICE, TEST_CONFIG, TRIP, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { JoinPage, takePendingInvite } from './join-page';

describe('JoinPage', () => {
  let httpTesting: HttpTestingController;
  const code = 'abcdefghijklmnopqrstuv';

  async function render(loggedIn: boolean) {
    if (loggedIn) {
      localStorage.setItem('quites.session', JSON.stringify(sessionFor(ALICE)));
    }
    TestBed.configureTestingModule({
      imports: [JoinPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(JoinPage);
    fixture.componentRef.setInput('code', code);
    TestBed.tick();
    return { fixture, element: fixture.nativeElement as HTMLElement, navigate };
  }

  afterEach(() => {
    httpTesting.verify();
    localStorage.clear();
  });

  it('sends a logged-out visitor to log in, remembering the invite', async () => {
    const { navigate } = await render(false);

    expect(navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: `/join/${code}` },
    });
    expect(takePendingInvite()).toBe(code);
  });

  it('shows the group and joins it', async () => {
    const { fixture, element, navigate } = await render(true);
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/invites/${code}`)
      .flush({ groupId: TRIP.id, name: 'Trip to Floripa', memberCount: 2, alreadyMember: false });
    await fixture.whenStable();

    expect(element.textContent).toContain('Trip to Floripa');
    element.querySelector<HTMLButtonElement>('.join')!.click();
    httpTesting
      .expectOne({ method: 'POST', url: `${TEST_CONFIG.apiUrl}/invites/${code}/join` })
      .flush(TRIP);

    expect(navigate).toHaveBeenCalledWith(['/groups', TRIP.id]);
  });

  it('says when the link no longer works', async () => {
    const { fixture, element } = await render(true);
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/invites/${code}`)
      .flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(element.textContent).toContain("doesn't work anymore");
  });
});
