import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface AppConfig {
  apiBaseUrl: string;
}

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG', {
  providedIn: 'root',
  factory: () => ({ apiBaseUrl: environment.apiBaseUrl })
});

export async function loadAppConfig(): Promise<AppConfig> {
  try {
    const response = await fetch('/config.json', { cache: 'no-store' });
    if (response.ok) {
      const payload = (await response.json()) as Partial<AppConfig>;
      if (typeof payload.apiBaseUrl === 'string') {
        return { apiBaseUrl: payload.apiBaseUrl };
      }
    }
  } catch {
    // Fall back to the compiled environment when runtime config is unavailable.
  }

  return { apiBaseUrl: environment.apiBaseUrl };
}
