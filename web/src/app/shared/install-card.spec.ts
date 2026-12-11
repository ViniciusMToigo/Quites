import { TestBed } from '@angular/core/testing';
import { AppInstall } from '../core/pwa/app-install';
import { InstallCard } from './install-card';

describe('InstallCard', () => {
  function offerInstall(outcome: 'accepted' | 'dismissed' = 'accepted') {
    const event = Object.assign(new Event('beforeinstallprompt', { cancelable: true }), {
      prompt: vi.fn(() => Promise.resolve()),
      userChoice: Promise.resolve({ outcome }),
    });
    window.dispatchEvent(event);
    return event;
  }

  async function render(dismissible = false) {
    TestBed.configureTestingModule({ imports: [InstallCard] });
    TestBed.inject(AppInstall).start();
    const fixture = TestBed.createComponent(InstallCard);
    fixture.componentRef.setInput('dismissible', dismissible);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => localStorage.clear());

  it('shows nothing until the browser offers installing', async () => {
    const { fixture, element } = await render();
    expect(element.querySelector('.install')).toBeNull();

    const offer = offerInstall();
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('.install')!.click();

    expect(offer.defaultPrevented).toBe(true); // the browser's own mini-bar stays hidden
    expect(offer.prompt).toHaveBeenCalled();
  });

  it('hides for good after "Not now"', async () => {
    const { fixture, element } = await render(true);
    offerInstall();
    await fixture.whenStable();

    element.querySelector<HTMLButtonElement>('.later')!.click();
    await fixture.whenStable();

    expect(element.querySelector('.card')).toBeNull();
    expect(localStorage.getItem('quites.installDismissed')).toBe('1');
  });
});
