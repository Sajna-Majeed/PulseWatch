import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideCharts, withDefaultRegisterables } from 'ng2-charts';
import { Dashboard } from './dashboard';

describe('Dashboard', () => {
  it('renders summary cards from the metrics API', async () => {
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideAnimationsAsync(),
        provideCharts(withDefaultRegisterables())
      ]
    }).compileComponents();

    const fixture = TestBed.createComponent(Dashboard);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    await flush(http, 'http://localhost:5080/api/endpoints?page=1&pageSize=100', {
      items: [
        {
          id: '11111111-1111-1111-1111-111111111111',
          name: 'Payments API',
          baseUrl: 'https://api.example.com/payments',
          httpMethod: 'GET',
          description: null,
          isActive: true,
          createdAt: '2026-12-28T04:00:00Z',
          updatedAt: '2026-12-28T04:00:00Z'
        }
      ],
      page: 1,
      pageSize: 100,
      totalCount: 1,
      totalPages: 1
    });

    await flushMatch(http, '/api/metrics/summary', {
      totalEndpoints: 1,
      activeEndpoints: 1,
      totalRequests: 240,
      averageResponseMs: 118.4,
      errorPercentage: 1.5,
      anomalyCount: 2,
      fromUtc: '2026-12-28T00:00:00Z',
      toUtc: '2026-12-28T06:00:00Z'
    });
    await flushMatch(http, '/api/metrics/history', []);
    await flushMatch(http, '/api/anomalies', []);

    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Total endpoints');
    expect(compiled.textContent).toContain('240');
    expect(compiled.textContent).toContain('118.4 ms');
    http.verify();
  });
});

async function flush(http: HttpTestingController, url: string, data: unknown): Promise<void> {
  const request = await waitForRequest(() => http.expectOne(url));
  request.flush(envelope(data));
}

async function flushMatch(http: HttpTestingController, path: string, data: unknown): Promise<void> {
  const request = await waitForRequest(() => http.expectOne((item) => item.url === `http://localhost:5080${path}`));
  request.flush(envelope(data));
}

async function waitForRequest<T>(factory: () => T): Promise<T> {
  for (let attempt = 0; attempt < 20; attempt++) {
    try {
      return factory();
    } catch {
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
  }

  return factory();
}

function envelope(data: unknown) {
  return {
    success: true,
    data,
    message: null,
    errors: [],
    timestampUtc: '2026-12-28T04:00:00Z'
  };
}
