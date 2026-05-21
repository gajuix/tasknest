import { Routes } from '@angular/router';

export const PROJECT_ROUTES: Routes = [
  {
    path: ':projectId',
    loadComponent: () =>
      import('./pages/project-detail.page').then(m => m.ProjectDetailPage),
  },
];
