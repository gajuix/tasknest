# TaskNest Frontend — Technical Specification

> **Bu doküman bir AI assistant (Claude API üzerinden VS Code) tarafından Angular frontend projesini sıfırdan uygulamak için yazılmıştır.**
> Backend zaten Phase 1-4'te tamamlandı, bu spec sadece Angular tarafı.

**Version:** 1.0.0
**Target:** Production-ready frontend connecting to TaskNest API at `http://localhost:5000` (dev) / Azure URL (prod).
**Companion docs:** `DESIGN_SYSTEM.md` (UI rules), `FRONTEND_IMPLEMENTATION_ORDER.md` (yol haritası)

---

## 1. Tech Stack

| Tool | Version | Purpose |
|---|---|---|
| Angular | 18 | SPA framework, standalone components |
| TypeScript | 5.x | Type safety |
| Angular Material | 18 | UI components (heavily customized) |
| RxJS | 7.x | Reactive programming, state |
| @microsoft/signalr | 8.x | Real-time updates |
| Angular CDK | 18 | Drag-drop, dialog, overlay |
| Lucide Angular | 0.x | Icon library |
| Inter font | latest | Typography (Google Fonts) |

**No Tailwind. No NgRx. No state management library.** State BehaviorSubject pattern ile feature service'lerde yönetilir.

---

## 2. Project Setup

### 2.1 Create Project

```bash
ng new tasknest-web --standalone --style=scss --routing --skip-git
cd tasknest-web

# Material
ng add @angular/material
# When prompted:
# - Theme: Custom
# - Set up global Angular Material typography: Yes
# - Animations: include

# Additional packages
npm install @microsoft/signalr lucide-angular
```

### 2.2 Workspace Folder Position

```
tasknest/                    # backend root
├── src/                     # backend code
├── tests/                   # backend tests
├── docs/                    # backend + frontend specs
└── tasknest-web/            # FRONTEND PROJECT — separate folder, sibling
    └── src/
```

Frontend, backend repo'sunun **alt klasörü** olur ama **kendi `package.json`'ı, `node_modules`, `dist`** vardır. `.gitignore` backend'in `node_modules`'ı izlemez.

---

## 3. Folder Structure

```
tasknest-web/src/
├── app/
│   ├── core/                    # Singleton services, infrastructure
│   │   ├── auth/
│   │   │   ├── auth.service.ts           # Login, logout, tokens
│   │   │   ├── auth.guard.ts             # CanActivate
│   │   │   ├── role.guard.ts             # Role-based route protection
│   │   │   ├── auth.interceptor.ts       # Attach JWT, refresh on 401
│   │   │   └── auth.models.ts            # User, LoginRequest types
│   │   ├── http/
│   │   │   ├── api-base.service.ts       # Base HTTP wrapper
│   │   │   ├── error-handler.interceptor.ts  # Global error handling
│   │   │   └── api-config.ts             # baseUrl, env-based
│   │   ├── realtime/
│   │   │   ├── board-realtime.service.ts # SignalR connection manager
│   │   │   └── realtime-events.ts        # Event type definitions
│   │   ├── current-user/
│   │   │   └── current-user.service.ts   # Current user state, BehaviorSubject
│   │   └── core.module.ts                # (not used in standalone, just for organization)
│   │
│   ├── shared/                  # Reusable components, pipes, directives
│   │   ├── components/
│   │   │   ├── avatar/
│   │   │   ├── empty-state/
│   │   │   ├── page-header/
│   │   │   ├── confirm-dialog/
│   │   │   ├── loading-skeleton/
│   │   │   ├── mention-input/             # @mention textarea
│   │   │   └── icon/                      # Lucide wrapper
│   │   ├── pipes/
│   │   │   ├── time-ago.pipe.ts           # "2 hours ago"
│   │   │   ├── duration.pipe.ts           # "1h 30m"
│   │   │   └── user-name.pipe.ts          # "Ada Lovelace"
│   │   ├── directives/
│   │   │   └── click-outside.directive.ts
│   │   └── types/
│   │       ├── api-types.ts               # DTOs from backend (matches API_CONTRACTS)
│   │       ├── paged-result.ts
│   │       └── enums.ts
│   │
│   ├── features/                # Feature modules (lazy-loaded routes)
│   │   ├── auth/
│   │   │   ├── pages/
│   │   │   │   ├── login.page.ts
│   │   │   │   ├── register-tenant.page.ts
│   │   │   │   ├── accept-invitation.page.ts
│   │   │   │   └── forgot-password.page.ts    # placeholder, not impl Phase 5
│   │   │   ├── components/
│   │   │   │   └── auth-card.component.ts     # shared card layout
│   │   │   └── auth.routes.ts
│   │   ├── dashboard/
│   │   │   ├── pages/
│   │   │   │   └── dashboard.page.ts
│   │   │   ├── components/
│   │   │   │   ├── stats-card.component.ts
│   │   │   │   ├── recent-activity.component.ts
│   │   │   │   └── my-tasks-widget.component.ts
│   │   │   └── dashboard.routes.ts
│   │   ├── workspaces/
│   │   │   ├── pages/
│   │   │   │   ├── workspace-list.page.ts
│   │   │   │   ├── workspace-detail.page.ts
│   │   │   │   └── workspace-settings.page.ts
│   │   │   ├── components/
│   │   │   │   ├── workspace-card.component.ts
│   │   │   │   └── workspace-members.component.ts
│   │   │   ├── workspaces.service.ts        # API calls
│   │   │   └── workspaces.routes.ts
│   │   ├── projects/
│   │   │   ├── pages/
│   │   │   │   ├── project-list.page.ts
│   │   │   │   ├── project-detail.page.ts   # Tabs: Boards, Members, Settings
│   │   │   │   └── project-settings.page.ts
│   │   │   ├── components/
│   │   │   │   ├── project-card.component.ts
│   │   │   │   └── project-members.component.ts
│   │   │   ├── projects.service.ts
│   │   │   └── projects.routes.ts
│   │   ├── boards/
│   │   │   ├── pages/
│   │   │   │   └── board.page.ts            # Kanban view, full-screen
│   │   │   ├── components/
│   │   │   │   ├── board-list-column.component.ts   # column with drag-drop
│   │   │   │   ├── task-card.component.ts           # draggable card
│   │   │   │   ├── task-detail-dialog.component.ts  # modal
│   │   │   │   ├── add-task-inline.component.ts
│   │   │   │   ├── list-header.component.ts
│   │   │   │   └── board-presence.component.ts      # "X is viewing"
│   │   │   ├── boards.service.ts
│   │   │   └── boards.routes.ts
│   │   ├── tasks/
│   │   │   ├── pages/
│   │   │   │   └── my-tasks.page.ts
│   │   │   ├── components/
│   │   │   │   ├── task-row.component.ts
│   │   │   │   ├── task-filters.component.ts
│   │   │   │   └── task-form.component.ts           # create/edit form
│   │   │   └── tasks.service.ts
│   │   ├── notifications/
│   │   │   ├── pages/
│   │   │   │   └── notifications.page.ts
│   │   │   ├── components/
│   │   │   │   ├── notification-bell.component.ts   # top bar bell with badge
│   │   │   │   └── notification-item.component.ts
│   │   │   ├── notifications.service.ts
│   │   │   └── notifications.routes.ts
│   │   ├── members/
│   │   │   ├── pages/
│   │   │   │   ├── members-list.page.ts
│   │   │   │   └── invite-member.page.ts
│   │   │   ├── components/
│   │   │   │   ├── member-row.component.ts
│   │   │   │   └── invitation-row.component.ts
│   │   │   └── members.service.ts
│   │   └── settings/
│   │       ├── pages/
│   │       │   └── settings.page.ts                  # tenant + user settings
│   │       └── settings.routes.ts
│   │
│   ├── layouts/                  # Top-level layouts
│   │   ├── app-shell/
│   │   │   ├── app-shell.component.ts               # Sidebar + top bar
│   │   │   ├── sidebar.component.ts
│   │   │   └── top-bar.component.ts
│   │   └── auth-layout/
│   │       └── auth-layout.component.ts             # Centered card layout
│   │
│   ├── app.component.ts                              # Root
│   ├── app.config.ts                                 # Providers, interceptors
│   └── app.routes.ts                                 # Top-level routes
│
├── assets/
│   ├── fonts/
│   └── icons/
├── environments/
│   ├── environment.ts                                # Dev: http://localhost:5000
│   └── environment.prod.ts                           # Prod: Azure URL
├── styles.scss                                       # Global + design tokens
├── styles/
│   ├── _tokens.scss                                  # CSS variables (from DESIGN_SYSTEM.md)
│   ├── _material-overrides.scss                      # Material theme + overrides
│   ├── _components.scss                              # .btn, .card, .input etc.
│   └── _utilities.scss                               # spacing, text utils
├── index.html
└── main.ts
```

**Standalone components everywhere.** No NgModules.

---

## 4. Routing Architecture

### 4.1 Top-Level Routes (`app.routes.ts`)

```typescript
export const routes: Routes = [
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes')
      .then(m => m.AUTH_ROUTES),
    canActivate: [redirectIfAuthenticated]
  },
  {
    path: '',
    loadComponent: () => import('./layouts/app-shell/app-shell.component')
      .then(c => c.AppShellComponent),
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { 
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/pages/dashboard.page')
          .then(c => c.DashboardPage)
      },
      { 
        path: 'workspaces',
        loadChildren: () => import('./features/workspaces/workspaces.routes')
          .then(m => m.WORKSPACE_ROUTES)
      },
      // ... projects, boards, tasks, notifications, members, settings
    ]
  },
  { path: '**', redirectTo: '/dashboard' }
];
```

### 4.2 Auth Routes

```
/auth/login
/auth/register
/auth/accept-invitation/:token
```

### 4.3 App Routes (Authenticated)

```
/dashboard                                    — Overview
/workspaces                                   — List of workspaces
/workspaces/:workspaceId                      — Workspace detail + projects
/workspaces/:workspaceId/settings             — Workspace settings (Admin only)
/projects/:projectId                          — Project detail (tabs: boards, members, settings)
/projects/:projectId/settings                 — Project settings
/boards/:boardId                              — Kanban board view (full-screen)
/tasks/my                                     — My tasks across all projects
/tasks/:taskId                                — Single task detail page (also modal in board)
/notifications                                — Full notifications list
/members                                      — Tenant members list (Owner/Admin only)
/members/invite                               — Invite member form (Owner/Admin only)
/settings                                     — User + tenant settings
```

### 4.4 Route Guards

- `authGuard` — must be authenticated; redirects to `/auth/login` if not
- `redirectIfAuthenticated` — opposite, used on auth routes
- `roleGuard(['Owner', 'Admin'])` — tenant-role check
- `projectMemberGuard` — resource-based (checks project membership before navigating to board)

### 4.5 Navigation Patterns

- **Top bar:** workspace switcher, search, notification bell, user menu
- **Sidebar:** Dashboard, Projects (collapsible by workspace), My Tasks, Notifications, Members, Settings
- **Breadcrumbs:** show on detail pages (Workspace > Project > Board)
- **Tabs:** project detail page (Boards / Members / Settings)

---

## 5. State Management

### 5.1 Philosophy: BehaviorSubject per Feature Service

No NgRx. Each feature has a service that holds state in `BehaviorSubject`s, exposes as `Observable`s.

**Example:**

```typescript
@Injectable({ providedIn: 'root' })
export class WorkspacesService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(ApiConfig);

  private readonly _workspaces$ = new BehaviorSubject<Workspace[]>([]);
  readonly workspaces$ = this._workspaces$.asObservable();

  private readonly _currentWorkspace$ = new BehaviorSubject<Workspace | null>(null);
  readonly currentWorkspace$ = this._currentWorkspace$.asObservable();

  loadAll(): Observable<Workspace[]> {
    return this.http.get<Workspace[]>(`${this.api.baseUrl}/api/workspaces`).pipe(
      tap(workspaces => this._workspaces$.next(workspaces))
    );
  }

  setCurrent(workspaceId: string): void {
    const current = this._workspaces$.value.find(w => w.id === workspaceId);
    this._currentWorkspace$.next(current ?? null);
  }

  create(dto: CreateWorkspaceDto): Observable<Workspace> {
    return this.http.post<Workspace>(`${this.api.baseUrl}/api/workspaces`, dto).pipe(
      tap(created => {
        this._workspaces$.next([...this._workspaces$.value, created]);
      })
    );
  }

  // ... update, delete with optimistic updates
}
```

### 5.2 Current User State

```typescript
@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  private readonly _user$ = new BehaviorSubject<UserInfo | null>(null);
  readonly user$ = this._user$.asObservable();
  readonly isAuthenticated$ = this._user$.pipe(map(u => u !== null));
  readonly tenantId$ = this._user$.pipe(map(u => u?.tenantId ?? null));
  readonly role$ = this._user$.pipe(map(u => u?.tenantRole ?? null));

  setUser(user: UserInfo | null): void {
    this._user$.next(user);
  }

  hasRole(role: 'Owner' | 'Admin' | 'Member'): Observable<boolean> {
    return this.user$.pipe(map(u => u?.tenantRole === role));
  }

  hasAnyRole(roles: string[]): Observable<boolean> {
    return this.user$.pipe(map(u => roles.includes(u?.tenantRole ?? '')));
  }
}
```

### 5.3 Optimistic Updates

For drag-drop and quick actions, **update UI immediately**, then call API. On error, **rollback**.

```typescript
moveTask(taskId: string, dto: MoveTaskDto): void {
  // 1. Snapshot current state
  const previousState = this._board$.value;
  
  // 2. Apply update locally (instant feedback)
  const updatedBoard = applyTaskMove(previousState, taskId, dto);
  this._board$.next(updatedBoard);
  
  // 3. Call API
  this.http.patch(`${this.api.baseUrl}/api/tasks/${taskId}/move`, dto).pipe(
    catchError(err => {
      // 4. Rollback on error
      this._board$.next(previousState);
      this.toastService.error('Görev taşınamadı, lütfen tekrar deneyin.');
      return EMPTY;
    })
  ).subscribe();
}
```

This pattern is **critical for kanban UX** — task should move on drop instantly, not after 200ms network roundtrip.

---

## 6. HTTP Layer

### 6.1 Auth Interceptor

```typescript
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const tokenService = inject(TokenService);
  const router = inject(Router);
  
  const token = tokenService.getAccessToken();
  
  // Add JWT to outgoing requests
  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;
  
  return next(authReq).pipe(
    catchError(error => {
      // On 401, try refresh once
      if (error.status === 401 && !req.url.includes('/auth/')) {
        return tokenService.refresh().pipe(
          switchMap(() => {
            const newToken = tokenService.getAccessToken();
            const retried = req.clone({
              setHeaders: { Authorization: `Bearer ${newToken}` }
            });
            return next(retried);
          }),
          catchError(() => {
            tokenService.clear();
            router.navigate(['/auth/login']);
            return throwError(() => error);
          })
        );
      }
      return throwError(() => error);
    })
  );
};
```

### 6.2 Error Handler Interceptor

```typescript
export const errorHandlerInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);
  
  return next(req).pipe(
    catchError(error => {
      // 400 validation errors — return errors for form display
      if (error.status === 400 && error.error?.errors) {
        return throwError(() => error.error);
      }
      
      // 422 business rule violations
      if (error.status === 422) {
        toast.warning(error.error?.message ?? 'İşlem gerçekleştirilemedi.');
        return throwError(() => error.error);
      }
      
      // 404 — return for caller to handle
      if (error.status === 404) {
        return throwError(() => error.error);
      }
      
      // 403 — show forbidden message
      if (error.status === 403) {
        toast.error('Bu işlem için yetkiniz yok.');
        return throwError(() => error.error);
      }
      
      // 5xx — generic error
      if (error.status >= 500) {
        toast.error('Sunucu hatası. Lütfen tekrar deneyin.');
      }
      
      return throwError(() => error);
    })
  );
};
```

### 6.3 Token Storage

**MVP'de:** `sessionStorage` (browser kapatılınca silinir, daha güvenli).
**Production'da:** `httpOnly cookie` (XSS koruması) — Phase 6'da değişir.

```typescript
export class TokenService {
  private readonly ACCESS_KEY = 'tasknest_access_token';
  private readonly REFRESH_KEY = 'tasknest_refresh_token';
  
  getAccessToken(): string | null {
    return sessionStorage.getItem(this.ACCESS_KEY);
  }
  
  setTokens(accessToken: string, refreshToken: string): void {
    sessionStorage.setItem(this.ACCESS_KEY, accessToken);
    sessionStorage.setItem(this.REFRESH_KEY, refreshToken);
  }
  
  clear(): void {
    sessionStorage.removeItem(this.ACCESS_KEY);
    sessionStorage.removeItem(this.REFRESH_KEY);
  }
  
  refresh(): Observable<AuthResponse> {
    const refreshToken = sessionStorage.getItem(this.REFRESH_KEY);
    if (!refreshToken) {
      return throwError(() => new Error('No refresh token'));
    }
    return this.http.post<AuthResponse>('/api/auth/refresh', { refreshToken })
      .pipe(tap(response => this.setTokens(response.accessToken, response.refreshToken)));
  }
}
```

---

## 7. SignalR Integration

### 7.1 BoardRealtimeService

```typescript
@Injectable({ providedIn: 'root' })
export class BoardRealtimeService {
  private connection: HubConnection | null = null;
  private currentBoardId: string | null = null;
  
  private readonly _taskMoved$ = new Subject<TaskMovedEvent>();
  readonly taskMoved$ = this._taskMoved$.asObservable();
  
  private readonly _taskCreated$ = new Subject<TaskDto>();
  readonly taskCreated$ = this._taskCreated$.asObservable();
  
  // ... other events: taskUpdated, taskDeleted, listCreated, etc.
  
  async connect(): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) return;
    
    this.connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiBaseUrl}/hubs/board`, {
        accessTokenFactory: () => this.tokenService.getAccessToken() ?? ''
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])  // retry pattern
      .build();
    
    // Register event handlers
    this.connection.on('TaskCreated', (task: TaskDto) => this._taskCreated$.next(task));
    this.connection.on('TaskMoved', (ev: TaskMovedEvent) => this._taskMoved$.next(ev));
    // ... others
    
    await this.connection.start();
  }
  
  async joinBoard(boardId: string): Promise<void> {
    if (this.currentBoardId === boardId) return;
    
    if (this.currentBoardId) {
      await this.leaveBoard(this.currentBoardId);
    }
    
    await this.connection!.invoke('JoinBoard', boardId);
    this.currentBoardId = boardId;
  }
  
  async leaveBoard(boardId: string): Promise<void> {
    await this.connection!.invoke('LeaveBoard', boardId);
    if (this.currentBoardId === boardId) this.currentBoardId = null;
  }
  
  async disconnect(): Promise<void> {
    await this.connection?.stop();
    this.connection = null;
  }
}
```

### 7.2 Component Usage

```typescript
@Component({ ... })
export class BoardPage implements OnInit, OnDestroy {
  private boardId = '';
  private destroy$ = new Subject<void>();
  
  ngOnInit(): void {
    this.boardId = this.route.snapshot.params['boardId'];
    
    // Connect + join
    this.realtimeService.connect()
      .then(() => this.realtimeService.joinBoard(this.boardId));
    
    // Subscribe to events
    this.realtimeService.taskMoved$
      .pipe(takeUntil(this.destroy$))
      .subscribe(ev => this.boardsService.applyTaskMove(ev));
    
    // ... other subscriptions
  }
  
  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    this.realtimeService.leaveBoard(this.boardId);
  }
}
```

### 7.3 Reconnection Strategy

- Automatic reconnect via SignalR's built-in retry
- On reconnect: rejoin current board automatically
- Show "Reconnecting..." indicator in top bar if disconnected > 2s

---

## 8. Forms

### 8.1 Reactive Forms Pattern

```typescript
@Component({ ... })
export class LoginPage {
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);
  
  loading = signal(false);
  
  form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]]
  });
  
  onSubmit(): void {
    if (this.form.invalid) return;
    
    this.loading.set(true);
    this.authService.login(this.form.getRawValue()).pipe(
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: (err) => {
        if (err.errorCode === 'INVALID_CREDENTIALS') {
          this.form.setErrors({ invalidCredentials: true });
        }
      }
    });
  }
}
```

### 8.2 Validation Display Pattern

```html
<div class="form-group">
  <label class="input-label" for="email">Email</label>
  <input
    id="email"
    type="email"
    class="input"
    [class.has-error]="form.controls.email.invalid && form.controls.email.touched"
    formControlName="email"
    autocomplete="email"
  />
  @if (form.controls.email.touched && form.controls.email.errors) {
    @if (form.controls.email.errors['required']) {
      <p class="input-error">E-posta gerekli.</p>
    }
    @if (form.controls.email.errors['email']) {
      <p class="input-error">Geçerli bir e-posta giriniz.</p>
    }
  }
</div>
```

Use **Angular 17+ control flow** (`@if`, `@for`) — modern, faster, no `*ngIf`.

### 8.3 Backend Validation Errors

When API returns 400 with field errors, apply to form:

```typescript
// Backend response:
// { errorCode: "VALIDATION_ERROR", errors: { "email": ["E-posta zaten kullanılıyor."] } }

this.authService.register(form).subscribe({
  error: (err) => {
    if (err.errorCode === 'VALIDATION_ERROR' && err.errors) {
      Object.keys(err.errors).forEach(field => {
        const control = this.form.get(field);
        if (control) {
          control.setErrors({ backend: err.errors[field][0] });
        }
      });
    }
  }
});
```

---

## 9. Drag-Drop (Angular CDK)

### 9.1 Board Implementation

```typescript
@Component({
  template: `
    <div cdkDropListGroup class="board-lists">
      @for (list of board.lists; track list.id) {
        <div class="list-column">
          <h3 class="list-header">{{ list.name }} <span class="badge">{{ list.tasks.length }}</span></h3>
          
          <div
            cdkDropList
            [cdkDropListData]="list.tasks"
            [cdkDropListConnectedTo]="connectedLists()"
            (cdkDropListDropped)="onTaskDrop($event)"
            class="list-tasks"
          >
            @for (task of list.tasks; track task.id) {
              <tn-task-card
                cdkDrag
                [task]="task"
                (click)="openTask(task.id)"
              />
            }
          </div>
          
          <button class="btn-ghost btn-sm" (click)="addTask(list.id)">
            <lucide-icon name="plus" [size]="16" /> Add task
          </button>
        </div>
      }
    </div>
  `
})
export class BoardPage {
  connectedLists = computed(() => 
    this.board().lists.map(l => `list-${l.id}`)
  );
  
  onTaskDrop(event: CdkDragDrop<Task[]>): void {
    if (event.previousContainer === event.container) {
      // Same column reorder
      moveItemInArray(event.container.data, event.previousIndex, event.currentIndex);
    } else {
      // Cross-column move
      transferArrayItem(
        event.previousContainer.data,
        event.container.data,
        event.previousIndex,
        event.currentIndex
      );
    }
    
    // Compute API call payload
    const task = event.container.data[event.currentIndex];
    const targetListId = this.findListIdByContainer(event.container);
    const afterTaskId = event.currentIndex > 0
      ? event.container.data[event.currentIndex - 1].id
      : null;
    const beforeTaskId = event.currentIndex < event.container.data.length - 1
      ? event.container.data[event.currentIndex + 1].id
      : null;
    
    // Optimistic update already applied above (moveItemInArray)
    // Now call API
    this.boardsService.moveTask(task.id, {
      targetListId,
      afterTaskId,
      beforeTaskId
    });
  }
}
```

### 9.2 Drag Preview Styling

Drag preview is the card itself + slight scale + shadow. SCSS:

```scss
.task-card.cdk-drag-preview {
  box-shadow: var(--shadow-lg);
  transform: rotate(2deg);  // çok hafif
}

.task-card.cdk-drag-placeholder {
  opacity: 0.4;
  background: var(--bg-muted);
}

.cdk-drop-list-dragging .task-card:not(.cdk-drag-placeholder) {
  transition: transform 250ms cubic-bezier(0, 0, 0.2, 1);
}
```

---

## 10. Mention Input (@username)

### 10.1 Component

```typescript
@Component({
  selector: 'tn-mention-input',
  template: `
    <div class="mention-wrapper">
      <textarea
        #textarea
        class="input mention-textarea"
        [(ngModel)]="value"
        (input)="onInput($event)"
        (keydown)="onKeyDown($event)"
      ></textarea>
      
      @if (showSuggestions()) {
        <div class="mention-dropdown" [style.top.px]="dropdownTop()">
          @for (member of suggestions(); track member.id; let i = $index) {
            <button
              class="mention-item"
              [class.active]="i === activeIndex()"
              (click)="selectMember(member)"
            >
              <tn-avatar [user]="member" [size]="20" />
              <span>{{ member.firstName }} {{ member.lastName }}</span>
              <span class="mention-username">@{{ deriveUsername(member) }}</span>
            </button>
          }
        </div>
      }
    </div>
  `
})
export class MentionInputComponent {
  @Input() projectId!: string;
  @Output() valueChange = new EventEmitter<string>();
  
  value = signal('');
  showSuggestions = signal(false);
  suggestions = signal<Member[]>([]);
  activeIndex = signal(0);
  dropdownTop = signal(0);
  
  // ... handle @ trigger, ArrowUp/Down navigation, Enter to select
}
```

### 10.2 Username Derivation

Match backend's `DeriveUsername` logic:

```typescript
function deriveUsername(firstName: string, lastName: string): string {
  const normalize = (s: string) => s
    .toLowerCase()
    .replace(/ı/g, 'i')
    .replace(/ş/g, 's')
    .replace(/ğ/g, 'g')
    .replace(/ç/g, 'c')
    .replace(/ö/g, 'o')
    .replace(/ü/g, 'u')
    .replace(/[^a-z0-9]/g, '');
  return `${normalize(firstName)}.${normalize(lastName)}`;
}
```

---

## 11. Notifications (In-App)

### 11.1 Bell Component

Top-right bell icon with unread count badge.

```typescript
@Component({
  selector: 'tn-notification-bell',
  template: `
    <button class="bell-button" (click)="toggleDropdown()">
      <lucide-icon name="bell" [size]="20" />
      @if (unreadCount() > 0) {
        <span class="bell-badge">{{ unreadCount() }}</span>
      }
    </button>
    
    @if (showDropdown()) {
      <div class="notification-dropdown" tnClickOutside (clickOutside)="showDropdown.set(false)">
        <div class="dropdown-header">
          <h4>Bildirimler</h4>
          @if (unreadCount() > 0) {
            <button class="btn-ghost btn-sm" (click)="markAllRead()">Tümünü oku</button>
          }
        </div>
        <div class="dropdown-list">
          @for (n of notifications(); track n.id) {
            <tn-notification-item [notification]="n" (click)="onClickNotification(n)" />
          } @empty {
            <div class="empty-state-small">Henüz bildirim yok.</div>
          }
        </div>
      </div>
    }
  `
})
```

### 11.2 Polling Strategy

- On app load: fetch unread count + 10 most recent
- Every 60s: re-fetch unread count (cheap)
- On dropdown open: re-fetch top 20 notifications
- SignalR notification events (Phase 5 polish): real-time updates

---

## 12. Toast Service

Simple toast for success/error messages.

```typescript
@Injectable({ providedIn: 'root' })
export class ToastService {
  private toasts$ = new BehaviorSubject<Toast[]>([]);
  
  success(message: string) { this.add('success', message); }
  error(message: string) { this.add('error', message); }
  warning(message: string) { this.add('warning', message); }
  info(message: string) { this.add('info', message); }
  
  private add(type: ToastType, message: string) {
    const toast: Toast = { id: Date.now(), type, message };
    this.toasts$.next([...this.toasts$.value, toast]);
    setTimeout(() => this.remove(toast.id), 4000);
  }
}
```

ToastContainerComponent in `app.component` displays them. Position: top-right.

---

## 13. Environment Configuration

```typescript
// environments/environment.ts
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000',
  signalRHubUrl: 'http://localhost:5000/hubs/board',
};

// environments/environment.prod.ts
export const environment = {
  production: true,
  apiBaseUrl: 'https://tasknest-api.azurewebsites.net',
  signalRHubUrl: 'https://tasknest-api.azurewebsites.net/hubs/board',
};
```

`angular.json` `fileReplacements` configured for prod build.

---

## 14. Build & Deploy

### 14.1 Dev

```bash
cd tasknest-web
ng serve --open
# Runs at http://localhost:4200
```

### 14.2 Production Build

```bash
ng build --configuration=production
# Outputs to dist/tasknest-web/browser
```

Output: static HTML/JS/CSS files. Deployable to:
- Azure Static Web Apps (free tier)
- Vercel
- Netlify
- Any static host

---

## 15. Coding Standards

### 15.1 Naming

- Components: `kebab-case.component.ts` → `LoginPage`, `TaskCardComponent`
- Services: `kebab-case.service.ts` → `AuthService`
- Files: kebab-case throughout
- Variables: camelCase
- Constants: UPPER_SNAKE_CASE
- CSS classes: kebab-case (`.task-card`, `.btn-primary`)

### 15.2 Component Standards

- **Standalone everywhere** — no NgModules
- **Inline templates** for simple components (< 50 lines)
- **Separate `.html` files** for complex pages
- **Use signals** for local state (`signal()`, `computed()`)
- **OnPush** change detection by default
- **`takeUntilDestroyed()`** for RxJS subscriptions (Angular 16+ feature)
- **Use `inject()` function** instead of constructor injection (more flexible)

```typescript
@Component({
  standalone: true,
  selector: 'app-example',
  imports: [CommonModule, ReactiveFormsModule],
  template: `...`,
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ExampleComponent {
  private readonly service = inject(SomeService);
  private readonly destroyRef = inject(DestroyRef);
  
  data = signal<Data[]>([]);
  loading = signal(false);
  filtered = computed(() => this.data().filter(d => d.active));
  
  ngOnInit() {
    this.service.load$.pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(data => this.data.set(data));
  }
}
```

### 15.3 Async Patterns

- **Prefer `async` pipe** in templates over manual subscribe
- **takeUntilDestroyed** for imperative subscriptions
- **No memory leaks** — always cleanup

### 15.4 Comments

**Code: English. Inline comments + JSDoc: Turkish** (Kaan's preference, same as backend).

```typescript
/**
 * Kullanıcının workspace'lerini yükler ve cache'ler.
 * SetCurrent ile aktif workspace belirlenebilir.
 */
loadAll(): Observable<Workspace[]> { ... }
```

---

## 16. Accessibility (A11Y)

- Skip link at top of body
- Focus visible always (CSS `:focus-visible` outline)
- Modal: focus trap, escape closes
- Form labels: every input has `<label>` or `aria-label`
- Drag-drop: keyboard alternative (arrow keys to move card)
- Color contrast: AA minimum

---

## 17. Testing

### 17.1 What We Test in Phase 5

- **Smoke tests:** Each page loads without errors
- **Auth flow:** Login → routes correctly to dashboard
- **Service tests:** API calls with HttpClientTestingModule
- **Drag-drop:** Component test that fires CdkDragDrop event

**No e2e tests in MVP** (Playwright/Cypress Phase 6 if needed).

### 17.2 Coverage Goal

- Services: 70%+
- Components: smoke tests only

---

## 18. Open Decisions

Items NOT decided here — Cline asks before implementing:

1. **Multi-workspace selector:** Top bar dropdown or sidebar tree? (Recommend: top bar)
2. **Project icon:** Emoji input or icon library picker? (Recommend: emoji input — simpler)
3. **Task detail:** Modal in board OR full page? (Recommend: modal in board, full page on direct URL)
4. **Comment reply:** Threading depth — 1 level (Slack) or unlimited (Reddit)? (Recommend: 1 level only)
5. **Notification permission:** Browser desktop notifications request? (Phase 6, skip MVP)
6. **Search:** Global search OR per-page filters? (MVP: per-page; global Phase 6)

---

## 19. Phase 5 Out of Scope

- Mobile responsive (desktop-first only, mobile in Phase 6)
- Dark mode (variables ready but not wired up)
- i18n / multi-language (Turkish only, hardcoded strings)
- PWA / offline mode
- Browser desktop notifications
- E2E tests
- Storybook
- Theme customization per tenant
- Search across all entities

---

## 20. Companion Documents

- **`DESIGN_SYSTEM.md`** — Colors, typography, spacing, component patterns, anti-patterns
- **`FRONTEND_IMPLEMENTATION_ORDER.md`** — DUR 13-17 step-by-step plan

Both must be read together with this spec.
