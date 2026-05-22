import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { roleGuard } from './core/auth/role.guard';

export const routes: Routes = [
  // Auth sayfaları — token varsa dashboard'a redirect
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES),
  },

  // Authenticated area — AppShell layout
  {
    path: '',
    loadComponent: () =>
      import('./layouts/app-shell/app-shell.component').then(m => m.AppShellComponent),
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/pages/dashboard.page').then(m => m.DashboardPage),
      },
      {
        path: 'workspaces',
        loadChildren: () =>
          import('./features/workspaces/workspaces.routes').then(m => m.WORKSPACE_ROUTES),
      },
      {
        path: 'projects',
        loadChildren: () =>
          import('./features/projects/projects.routes').then(m => m.PROJECT_ROUTES),
      },
      {
        path: 'boards/:boardId',
        loadComponent: () =>
          import('./features/boards/pages/board.page').then(m => m.BoardPage),
      },
      {
        path: 'tasks/my',
        loadComponent: () =>
          import('./features/tasks/pages/my-tasks.page').then(m => m.MyTasksPage),
      },
      {
        path: 'tasks/:taskId',
        loadComponent: () =>
          import('./features/tasks/pages/task-detail.page').then(m => m.TaskDetailPage),
      },
      {
        path: 'notifications',
        loadComponent: () =>
          import('./features/notifications/pages/notifications.page').then(m => m.NotificationsPage),
      },
      {
        path: 'members',
        loadComponent: () =>
          import('./features/members/pages/members-list.page').then(m => m.MembersListPage),
        canActivate: [roleGuard(['Owner', 'Admin'])],
      },
      {
        path: 'members/invite',
        loadComponent: () =>
          import('./features/members/pages/invite-member.page').then(m => m.InviteMemberPage),
        canActivate: [roleGuard(['Owner', 'Admin'])],
      },
      {
        path: 'settings',
        loadComponent: () =>
          import('./features/settings/pages/settings.page').then(m => m.SettingsPage),
      },
    ],
  },

  { path: '**', redirectTo: 'dashboard' },
];
