import { TestBed } from '@angular/core/testing';
import { ALICE, BOB, sessionFor } from '../../../testing/test-config';
import { SECURE_STORE, SecureStore, SessionStorage } from './session-storage';

/** Stands in for the Android Keystore / iOS Keychain. */
class FakeSecureStore implements SecureStore {
  readonly items = new Map<string, string>();
  get = vi.fn(async (key: string) => this.items.get(key) ?? null);
  set = vi.fn(async (key: string, value: string) => void this.items.set(key, value));
  remove = vi.fn(async (key: string) => void this.items.delete(key));
}

describe('SessionStorage', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  function create(secure: SecureStore | null): SessionStorage {
    TestBed.configureTestingModule({ providers: [{ provide: SECURE_STORE, useValue: secure }] });
    return TestBed.inject(SessionStorage);
  }

  describe('in a browser', () => {
    it('keeps the session in localStorage', () => {
      const storage = create(null);

      storage.save(sessionFor(ALICE));
      expect(JSON.parse(localStorage.getItem('quites.session')!).user).toEqual(ALICE);
      expect(storage.load()?.user).toEqual(ALICE);

      storage.clear();
      expect(storage.load()).toBeNull();
    });
  });

  describe('in the mobile app', () => {
    it('keeps the session in secure storage, never in localStorage', async () => {
      const secure = new FakeSecureStore();
      const storage = create(secure);
      await storage.hydrate();

      storage.save(sessionFor(ALICE));

      expect(secure.items.get('quites.session')).toContain(ALICE.id);
      expect(localStorage.getItem('quites.session')).toBeNull();
      expect(storage.load()?.user).toEqual(ALICE);
    });

    it('restores the saved session at startup', async () => {
      const secure = new FakeSecureStore();
      secure.items.set('quites.session', JSON.stringify(sessionFor(BOB)));
      const storage = create(secure);

      expect(storage.load()).toBeNull();
      await storage.hydrate();
      expect(storage.load()?.user).toEqual(BOB);
    });

    it('moves a session left in localStorage by an earlier version', async () => {
      localStorage.setItem('quites.session', JSON.stringify(sessionFor(ALICE)));
      const secure = new FakeSecureStore();
      const storage = create(secure);

      await storage.hydrate();

      expect(storage.load()?.user).toEqual(ALICE);
      expect(secure.items.has('quites.session')).toBe(true);
      expect(localStorage.getItem('quites.session')).toBeNull();
    });

    it('removes the session on logout', async () => {
      const secure = new FakeSecureStore();
      const storage = create(secure);
      await storage.hydrate();
      storage.save(sessionFor(ALICE));

      storage.clear();

      expect(storage.load()).toBeNull();
      expect(secure.remove).toHaveBeenCalledWith('quites.session');
    });
  });
});
