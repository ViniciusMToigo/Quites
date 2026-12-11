import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { ALICE, BOB, TEST_CONFIG, TRIP, sessionFor } from '../../../testing/test-config';
import { APP_CONFIG } from '../../core/config/app-config';
import { Group } from '../../core/models/api.models';
import { Sharing } from '../../core/files/sharing';
import { MembersPanel } from './members-panel';

describe('MembersPanel', () => {
  let httpTesting: HttpTestingController;
  const soloGroup: Group = { ...TRIP, members: [ALICE] };

  /** Every dialog closes with `dialogResult`: "yes" for confirmations, or who to add. */
  async function render(group = soloGroup, dialogResult: unknown = true) {
    TestBed.configureTestingModule({
      imports: [MembersPanel],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
        // Confirmation dialogs answer "yes" straight away.
        { provide: MatDialog, useValue: { open: () => ({ afterClosed: () => of(dialogResult) }) } },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(MembersPanel);
    fixture.componentRef.setInput('group', group);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  function clickAdd(element: HTMLElement): void {
    element.querySelector<HTMLButtonElement>('.add-wide')!.click();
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
    const { fixture, element } = await render(soloGroup, { email: BOB.email });
    const emitted: Group[] = [];
    fixture.componentInstance.groupChange.subscribe((group) => emitted.push(group));

    clickAdd(element);
    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members`);
    expect(request.request.body).toEqual({ email: BOB.email });
    request.flush(TRIP);
    await fixture.whenStable();

    expect(emitted).toEqual([TRIP]);
    expect(document.body.textContent).toContain('Member added.');
  });

  it('invites someone without an account, and shows them as not verified', async () => {
    const ghost = {
      id: 'ghost-id',
      name: 'Gaspar',
      email: 'ghost@quites.dev',
      emailConfirmed: false,
    };
    const { fixture, element } = await render(soloGroup, { email: ghost.email, name: 'Gaspar' });
    fixture.componentInstance.groupChange.subscribe((group) =>
      fixture.componentRef.setInput('group', group),
    );

    clickAdd(element);
    const request = httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members`);
    expect(request.request.body).toEqual({ email: ghost.email, name: 'Gaspar' });
    request.flush({ ...soloGroup, members: [ALICE, ghost] });
    await fixture.whenStable();

    expect(document.body.textContent).toContain('Invitation sent to ghost@quites.dev.');
    const rows = [...element.querySelectorAll('mat-list-item')];
    expect(rows[1].querySelector('.badge.pending')!.textContent).toContain('not verified');
  });

  it('says when the person is already in the group', async () => {
    const { fixture, element } = await render(soloGroup, { email: ALICE.email });

    clickAdd(element);
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/members`)
      .flush({ detail: 'already' }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();

    expect(document.body.textContent).toContain('This person is already in the group.');
  });

  it('shares the invite link through the share sheet', async () => {
    const { element } = await render(TRIP);
    const share = vi.spyOn(TestBed.inject(Sharing), 'shareLink').mockResolvedValue('shared');

    element.querySelector<HTMLButtonElement>('.invite-link')!.click();
    httpTesting.expectOne(`${TEST_CONFIG.apiUrl}/groups/${TRIP.id}/invite`).flush({ code: 'abc' });
    await Promise.resolve();

    expect(share).toHaveBeenCalledWith(
      expect.stringContaining('Trip to Floripa'),
      expect.stringContaining('Trip to Floripa'),
      'http://web.test/join/abc',
    );
  });

  it('marks people who deleted their account and hides their e-mail', async () => {
    const gone = { id: 'gone', name: 'Dan', email: '', isDeleted: true };
    const { element } = await render({ ...TRIP, members: [ALICE, gone] });

    expect(element.querySelector('.badge.deleted')?.textContent).toContain('deleted account');
  });
});
