import { TestBed } from '@angular/core/testing';
import {
  HIDE_NATIVE_SPLASH,
  OPENING_ANIMATION_MS,
  OpeningAnimation,
  PREFERS_REDUCED_MOTION,
} from './opening-animation';

describe('OpeningAnimation', () => {
  afterEach(() => vi.useRealTimers());

  function render(reducedMotion: boolean) {
    const hideNativeSplash = vi.fn(() => Promise.resolve());
    TestBed.configureTestingModule({
      imports: [OpeningAnimation],
      providers: [
        { provide: HIDE_NATIVE_SPLASH, useValue: hideNativeSplash },
        { provide: PREFERS_REDUCED_MOTION, useValue: reducedMotion },
      ],
    });
    const fixture = TestBed.createComponent(OpeningAnimation);
    const finished = vi.fn();
    fixture.componentInstance.finished.subscribe(finished);
    // Renders synchronously (and runs afterNextRender), so it also works with fake timers.
    TestBed.tick();
    return { hideNativeSplash, finished };
  }

  it('hides the native launch screen and finishes after the animation', () => {
    vi.useFakeTimers();
    const { hideNativeSplash, finished } = render(false);

    expect(hideNativeSplash).toHaveBeenCalledOnce();
    expect(finished).not.toHaveBeenCalled();

    vi.advanceTimersByTime(OPENING_ANIMATION_MS);
    expect(finished).toHaveBeenCalledOnce();
  });

  it('skips the animation when the user prefers reduced motion', () => {
    const { hideNativeSplash, finished } = render(true);

    expect(hideNativeSplash).toHaveBeenCalledOnce();
    expect(finished).toHaveBeenCalledOnce();
  });
});
