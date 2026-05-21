import { Routes } from '@angular/router';

export const WORKSPACE_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/workspace-list.page').then(m => m.WorkspaceListPage),
  },
  {
    path: ':workspaceId',
    loadComponent: () =>
      import('./pages/workspace-detail.page').then(m => m.WorkspaceDetailPage),
  },
];
