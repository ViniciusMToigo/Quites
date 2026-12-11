import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TEST_CONFIG } from '../../testing/test-config';
import { APP_CONFIG } from '../core/config/app-config';
import { Avatar } from './avatar';

describe('Avatar', () => {
  let httpTesting: HttpTestingController;

  async function render(inputs: Record<string, unknown>) {
    TestBed.configureTestingModule({
      imports: [Avatar],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Avatar);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  afterEach(() => httpTesting.verify());

  it('shows the initials without a photo', async () => {
    const { element } = await render({ path: 'users/u1', name: 'Ana Maria Souza' });

    expect(element.textContent!.trim()).toBe('AM');
  });

  it('fetches the photo with its id in the address', async () => {
    URL.createObjectURL = vi.fn(() => 'blob:photo');
    const { fixture, element } = await render({ path: 'users/u1', photoId: 'p1', name: 'Ana' });

    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/users/u1/photo?v=p1`)
      .flush(new Blob(['x'], { type: 'image/jpeg' }));
    await fixture.whenStable();

    expect(element.querySelector('img')?.getAttribute('src')).toBe('blob:photo');
  });
});
