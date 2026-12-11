import { TestBed } from '@angular/core/testing';
import { SLOW_AFTER_MS, ServerWait } from './server-wait';

describe('ServerWait', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('says the server is slow only after a request waited a few seconds', () => {
    const wait = TestBed.inject(ServerWait);
    const quick = wait.track();
    const slow = wait.track();

    vi.advanceTimersByTime(SLOW_AFTER_MS - 1);
    quick();
    expect(wait.waiting()).toBe(false);

    vi.advanceTimersByTime(1);
    expect(wait.waiting()).toBe(true);

    slow();
    expect(wait.waiting()).toBe(false);
  });
});
