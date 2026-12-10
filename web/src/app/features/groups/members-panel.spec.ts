import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { ALICE, BOB, TEST_CONFIG, TRIP, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { Group } from '../../core/models/api.models';
import { MembersPanel } from './members-panel';

describe('MembersPanel', () => {
  let httpTesting: HttpTestingController;
  const soloGroup: Group = { ...TRIP, members: [ALICE] };

  async function render(group = soloGroup) {
    TestBed.configureTestingModule({
      imports: [MembersPanel],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
        // Confirmation dialogs answer "yes" straight away.
        { provide: MatDialog, useValue: { open: () => ({ afterClosed: () => of(true) }) } },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(MembersPanel);
    fixture.componentRef.setInput('group', group);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  function submitEmail(element: HTMLElement, email: string): void {
    const input = element.querySelector<HTMLInputElement>('input[type=email]')!;
    input.value = email;
    input.dispatchEvent(new Event('input'));
    element.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
  }

  afterEach(() => httpTesting.verify());

  it('lists members and marks the manager', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Alice');
    expect(element.querySelector('.badge')?.textContent).toContain('manager');
  });

  describe('as a member who does not manage the group', () => {
    beforeEach(() => localStorage.setItem('quites.session', JSON.stringify(sessionFor(BOB))));
    afterEach(() => localStorage.clear());

    it('only offers options on their own row', async () => {
      const { element } = await render(TRIP);

      const rows = [...element.querySelectorAll('mat-list-item')];
      expect(rows.map((row) => row.querySelector('button') !== null)).toEqual([false, true]);
    });

    it('leaves the group after confirming, and says so', async () => {
      const { fixture } = await render(TRIP);
      let left = false;
      fixture.componentInstance.left.subscribe(() => (left = true));

      (fixture.componentInstance as unknown as { leave(): void }).leave();
      httpTesting
        .expectOne({
          method: 'DELETE',
          url: `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members/${BOB.id}`,
        })
        .flush(null);

      expect(left).toBe(true);
    });

    it('explains a 409: debts must be paid before leaving', async () => {
      const { fixture } = await render(TRIP);

      (fixture.componentInstance as unknown as { leave(): void }).leave();
      httpTesting
        .expectOne({
          method: 'DELETE',
          url: `${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members/${BOB.id}`,
        })
        .flush(null, { status: 409, statusText: 'Conflict' });
      await fixture.whenStable();

      expect(document.body.textContent).toContain('Record the payments before leaving.');
    });
  });

  it('adds a member by email and emits the updated group', async () => {
    const { fixture, element } = await render();
    const emitted: Group[] = [];
    fixture.componentInstance.groupChange.subscribe((group) => emitted.push(group));

    submitEmail(element, BOB.email);
    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members`);
    expect(request.request.body).toEqual({ email: BOB.email });
    request.flush(TRIP);
    await fixture.whenStable();

    expect(emitted).toEqual([TRIP]);
  });

  it('shows the API error when the user does not exist', async () => {
    const { fixture, element } = await render();

    submitEmail(element, 'ghost@quites.dev');
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members`)
      .flush(
        { detail: "User 'ghost@quites.dev' was not found." },
        { status: 404, statusText: 'Not Found' },
      );
    await fixture.whenStable();

    expect(element.querySelector('.hint-error')?.textContent).toContain(
      'No Quites account uses this email.',
    );
  });
});
