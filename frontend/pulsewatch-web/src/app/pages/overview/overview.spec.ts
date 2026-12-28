import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Overview } from './overview';

describe('Overview', () => {
  it('should render platform status from the health API', async () => {
    await TestBed.configureTestingModule({
      imports: [Overview],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    const fixture = TestBed.createComponent(Overview);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    http.expectOne('http://localhost:5080/api/health').flush({
      success: true,
      data: {
        status: 'Healthy',
        api: 'Healthy',
        database: 'Healthy',
        timestampUtc: '2026-12-28T04:00:00Z'
      },
      message: null,
      errors: [],
      timestampUtc: '2026-12-28T04:00:00Z'
    });

    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Healthy');
    http.verify();
  });
});
