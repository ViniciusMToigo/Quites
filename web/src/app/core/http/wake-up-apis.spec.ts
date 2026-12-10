import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TEST_CONFIG } from '../../../testing/test-config';
import { APP_CONFIG } from '../config/app-config';
import { wakeUpApis } from './wake-up-apis';

describe('wakeUpApis', () => {
  it('pings both APIs and ignores failures', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: TEST_CONFIG },
      ],
    });
    const httpTesting = TestBed.inject(HttpTestingController);

    TestBed.runInInjectionContext(() => wakeUpApis());

    httpTesting.expectOne(`${TEST_CONFIG.authApiUrl}/health`).flush({ status: 'Healthy' });
    httpTesting
      .expectOne(`${TEST_CONFIG.apiUrl}/health`)
      .flush(null, { status: 503, statusText: 'Service Unavailable' });
    httpTesting.verify();
  });
});
