import { Routes } from '@angular/router';
import { Shell } from './layout/shell/shell';
import { AnomaliesPage } from './pages/anomalies/anomalies';
import { Dashboard } from './pages/dashboard/dashboard';
import { EndpointDetailsPage } from './pages/endpoint-details/endpoint-details';
import { EndpointsPage } from './pages/endpoints/endpoints';
import { ForecastsPage } from './pages/forecasts/forecasts';
import { ModelsPage } from './pages/models/models';
import { NotFoundPage } from './pages/not-found/not-found';

export const routes: Routes = [
  {
    path: '',
    component: Shell,
    children: [
      { path: '', component: Dashboard },
      { path: 'endpoints', component: EndpointsPage },
      { path: 'endpoints/:id', component: EndpointDetailsPage },
      { path: 'anomalies', component: AnomaliesPage },
      { path: 'forecasts', component: ForecastsPage },
      { path: 'models', component: ModelsPage },
      { path: '**', component: NotFoundPage }
    ]
  }
];
