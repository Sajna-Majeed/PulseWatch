import { Routes } from '@angular/router';
import { Shell } from './layout/shell/shell';
import { Overview } from './pages/overview/overview';
import { Placeholder } from './pages/placeholder/placeholder';

export const routes: Routes = [
  {
    path: '',
    component: Shell,
    children: [
      { path: '', component: Overview },
      {
        path: 'endpoints',
        component: Placeholder,
        data: {
          title: 'Endpoints',
          description: 'Endpoint registration will be added in the next module.'
        }
      },
      {
        path: 'anomalies',
        component: Placeholder,
        data: {
          title: 'Anomalies',
          description: 'ML.NET anomaly events will appear here after detection is implemented.'
        }
      },
      {
        path: 'forecasts',
        component: Placeholder,
        data: {
          title: 'Forecasts',
          description: 'Traffic forecasts will appear here after the SSA model is implemented.'
        }
      },
      {
        path: 'models',
        component: Placeholder,
        data: {
          title: 'Models',
          description: 'Model versions and evaluation history will appear here after training is implemented.'
        }
      }
    ]
  }
];
