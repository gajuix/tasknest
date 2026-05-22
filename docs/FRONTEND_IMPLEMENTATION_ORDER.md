# TaskNest Frontend — Implementation Order (Phase 5)

> **Bu doküman Phase 5 boyunca Cline'ın takip edeceği adım adım yol haritasıdır.**
> Her DUR yarı-otonom çalışılır, sonunda Kaan onayı alınır.

**Bağımlılıklar:**
- Backend Phase 1-4 tamamlanmış (Phase 4 sonu API canlıda veya localhost'ta çalışır)
- `FRONTEND_SPEC.md` ve `DESIGN_SYSTEM.md` okunmuş ve referans olarak hazır

---

## Genel Çalışma Modu

Phase 5 = 5 DUR. Backend phase'leriyle aynı disiplin:

| DUR | İçerik | Tahmini Süre |
|---|---|---|
| **DUR 13** | Angular Setup + Design Tokens + Auth Flow | ~50 dk |
| **DUR 14** | App Shell + Workspaces + Projects | ~45 dk |
| **DUR 15** | Boards + Kanban + Drag-Drop + SignalR | ~60 dk |
| **DUR 16** | Tasks Detail + Comments + Mentions + Notifications | ~50 dk |
| **DUR 17** | Polish + Members + Settings + Deploy Hazırlık | ~40 dk |

**Toplam Phase 5 tahmini:** 3.5 - 4.5 saat aktif iş.

Her DUR sonu Cline şunları teslim eder:
1. Çalışan `ng serve` (hata yok)
2. Yeni dosyalar listesi
3. Önemli komponentlerin kısa açıklaması
4. Manuel test edilebilir akışlar
5. Bir sonraki DUR için açık kalan sorular (varsa)

---

## DUR 13 — Angular Setup + Design Tokens + Auth Flow

### Hedef

Çalışan Angular projesi + design system entegre + login/register/accept-invitation sayfaları çalışıyor.

### 1. Project Initialization

```bash
# Backend repo root'tan:
cd D:\Projeler\tasknest
ng new tasknest-web --standalone --style=scss --routing --skip-git --skip-tests=false
cd tasknest-web

# Material 18
ng add @angular/material
# Prompts:
# - Theme: Custom
# - Set up typography: Yes
# - Animations: Include

# Additional packages
npm install @microsoft/signalr@8 lucide-angular
```

### 2. Folder Structure

`FRONTEND_SPEC.md` Section 3'te belirtilen klasör yapısını oluştur:

```
src/app/
├── core/
├── shared/
├── features/
├── layouts/
├── app.component.ts
├── app.config.ts
└── app.routes.ts

src/styles/
├── _tokens.scss
├── _material-overrides.scss
├── _components.scss
└── _utilities.scss
```

### 3. Design Tokens (`src/styles.scss`)

`DESIGN_SYSTEM.md` Section 2'deki **tüm CSS variable'ları** `src/styles/_tokens.scss`'e yaz. Light mode aktif, dark mode variable'ları tanımlı ama yorum satırı olarak `[data-theme="dark"]` bloğu hazır beklesin.

`src/styles.scss`:

```scss
@use '@angular/material' as mat;
@import 'styles/tokens';
@import 'styles/material-overrides';
@import 'styles/components';
@import 'styles/utilities';

// Inter font
@import url('https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600&display=swap');

* {
  box-sizing: border-box;
}

html, body {
  margin: 0;
  padding: 0;
  font-family: var(--font-sans);
  background: var(--bg-page);
  color: var(--text-primary);
  font-size: var(--text-sm);
  line-height: 1.5;
  -webkit-font-smoothing: antialiased;
}
```

### 4. Component Classes (`_components.scss`)

`DESIGN_SYSTEM.md` Section 5'teki tüm component class'larını yaz:
- `.btn`, `.btn-primary`, `.btn-secondary`, `.btn-ghost`, `.btn-danger`, `.btn-sm`, `.btn-lg`
- `.input`, `.input-label`, `.input-helper`, `.input-error`
- `.card`, `.card-header`, `.card-title`
- `.modal-overlay`, `.modal`
- `.badge`, `.badge-success`, `.badge-warning`, `.badge-danger`, `.badge-info`
- `.table`
- `.empty-state`, `.empty-state-icon`, `.empty-state-title`, `.empty-state-description`
- `.skeleton`

### 5. Environment Config

```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000',
  signalRHubUrl: 'http://localhost:5000/hubs/board',
};

// src/environments/environment.prod.ts (placeholder)
export const environment = {
  production: true,
  apiBaseUrl: 'REPLACE_WITH_AZURE_URL',
  signalRHubUrl: 'REPLACE_WITH_AZURE_URL/hubs/board',
};
```

`angular.json` `fileReplacements` ayarla (production build için).

### 6. API Types (`src/app/shared/types/api-types.ts`)

Backend'in `API_CONTRACTS.md`'deki TÜM DTO'larını TypeScript interface'leri olarak yaz. Backend'den birebir kopyala (UserDto, WorkspaceDto, ProjectDto, TaskDto, vb.).

```typescript
export interface UserInfo {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  avatarUrl: string;
  tenantRole: 'Owner' | 'Admin' | 'Member';
  tenantId: string;
  tenantSlug: string;
  tenantCompanyName: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  user: UserInfo;
  tenant: TenantDto;
}

// ... tüm DTO'lar
```

### 7. Core Services

#### 7.1 TokenService

`FRONTEND_SPEC.md` Section 6.3'teki gibi sessionStorage tabanlı token yönetimi.

#### 7.2 ApiConfig

```typescript
@Injectable({ providedIn: 'root' })
export class ApiConfig {
  readonly baseUrl = environment.apiBaseUrl;
  readonly hubUrl = environment.signalRHubUrl;
}
```

#### 7.3 AuthService

```typescript
@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private tokenService = inject(TokenService);
  private currentUserService = inject(CurrentUserService);
  private api = inject(ApiConfig);
  
  login(dto: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.api.baseUrl}/api/auth/login`, dto).pipe(
      tap(response => {
        this.tokenService.setTokens(response.accessToken, response.refreshToken);
        this.currentUserService.setUser(response.user);
      })
    );
  }
  
  registerTenant(dto: RegisterTenantRequest): Observable<AuthResponse> { /* ... */ }
  
  acceptInvitation(token: string, password: string): Observable<AuthResponse> { /* ... */ }
  
  logout(): Observable<void> {
    return this.http.post<void>(`${this.api.baseUrl}/api/auth/logout`, {}).pipe(
      tap(() => {
        this.tokenService.clear();
        this.currentUserService.setUser(null);
      })
    );
  }
  
  loadCurrentUser(): Observable<UserInfo> {
    return this.http.get<UserInfo>(`${this.api.baseUrl}/api/auth/me`).pipe(
      tap(user => this.currentUserService.setUser(user))
    );
  }
}
```

#### 7.4 Interceptors

`FRONTEND_SPEC.md` Section 6.1 + 6.2'deki gibi:
- `authInterceptor` — JWT attach + 401 refresh
- `errorHandlerInterceptor` — global error handling

`app.config.ts`'de provideHttpClient ile register et.

### 8. Auth Layout

`src/app/layouts/auth-layout/auth-layout.component.ts`:

```typescript
@Component({
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="auth-layout">
      <div class="auth-card-wrapper">
        <h1 class="auth-brand">TaskNest</h1>
        <router-outlet />
      </div>
    </div>
  `,
  styles: [`
    .auth-layout {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      background: var(--bg-page);
      padding: var(--space-6);
    }
    .auth-card-wrapper {
      width: 100%;
      max-width: 400px;
    }
    .auth-brand {
      text-align: center;
      font-size: var(--text-xl);
      font-weight: 600;
      letter-spacing: -0.01em;
      margin-bottom: var(--space-8);
    }
  `]
})
export class AuthLayoutComponent {}
```

### 9. Auth Pages

#### 9.1 LoginPage

`src/app/features/auth/pages/login.page.ts`:

```typescript
@Component({
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, CommonModule],
  template: `
    <div class="card">
      <h2 class="card-title">Hesabına giriş yap</h2>
      
      <form [formGroup]="form" (ngSubmit)="onSubmit()">
        <div class="form-group">
          <label class="input-label" for="email">E-posta</label>
          <input
            id="email"
            type="email"
            class="input"
            formControlName="email"
            autocomplete="email"
          />
          @if (form.controls.email.touched && form.controls.email.errors) {
            <p class="input-error">Geçerli bir e-posta giriniz.</p>
          }
        </div>
        
        <div class="form-group">
          <label class="input-label" for="password">Parola</label>
          <input
            id="password"
            type="password"
            class="input"
            formControlName="password"
            autocomplete="current-password"
          />
        </div>
        
        @if (form.errors?.['invalidCredentials']) {
          <p class="input-error">E-posta veya parola hatalı.</p>
        }
        
        <button
          type="submit"
          class="btn btn-primary"
          style="width: 100%; justify-content: center;"
          [disabled]="form.invalid || loading()"
        >
          {{ loading() ? 'Giriş yapılıyor...' : 'Giriş yap' }}
        </button>
      </form>
      
      <div class="auth-footer">
        <a routerLink="/auth/register" class="auth-link">Yeni hesap oluştur</a>
      </div>
    </div>
  `
})
export class LoginPage {
  // ... form, onSubmit
}
```

#### 9.2 RegisterTenantPage

5 input: companyName, slug, ownerFirstName, ownerLastName, ownerEmail, ownerPassword.

Slug otomatik suggest: companyName değiştikçe lowercase + Turkish normalize + hyphenate.

#### 9.3 AcceptInvitationPage

Route: `/auth/accept-invitation/:token`

OnInit'te token'ı route param'dan al, GET `/api/auth/invitation/:token` ile detayı çek. Eğer geçersiz → "Bu davet geçersiz veya kullanılmış" mesajı.

Geçerliyse: kullanıcının firstName, lastName, email zaten dolu (sadece password girer).

### 10. Auth Guards

#### 10.1 authGuard

```typescript
export const authGuard: CanActivateFn = () => {
  const tokenService = inject(TokenService);
  const router = inject(Router);
  
  if (tokenService.getAccessToken()) {
    return true;
  }
  return router.createUrlTree(['/auth/login']);
};
```

#### 10.2 redirectIfAuthenticated

```typescript
export const redirectIfAuthenticated: CanActivateFn = () => {
  const tokenService = inject(TokenService);
  const router = inject(Router);
  
  if (tokenService.getAccessToken()) {
    return router.createUrlTree(['/dashboard']);
  }
  return true;
};
```

### 11. APP_INITIALIZER — Auto-Load User on Refresh

Sayfa yenilendiğinde token varsa user'ı load et:

```typescript
// app.config.ts
export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor, errorHandlerInterceptor])),
    provideAnimations(),
    {
      provide: APP_INITIALIZER,
      multi: true,
      useFactory: (auth: AuthService, token: TokenService) => () => {
        if (token.getAccessToken()) {
          return auth.loadCurrentUser().pipe(catchError(() => of(null))).toPromise();
        }
        return Promise.resolve();
      },
      deps: [AuthService, TokenService]
    }
  ]
};
```

### 12. Toast Service

`FRONTEND_SPEC.md` Section 12'deki gibi basit toast. ToastContainerComponent root'ta render.

### 13. Test Edilebilir Akışlar (DUR 13 Bitince)

1. `ng serve` → http://localhost:4200 açılır
2. Otomatik `/auth/login`'a redirect
3. `/auth/register` → tenant + owner oluştur → token al → `/dashboard`'a redirect
4. `/dashboard` boş bir sayfa (DUR 14'te dolacak)
5. Sayfa refresh → kullanıcı hala authenticated
6. Console'da hata yok

### 14. DUR 13 Bitiş Teslim

- `ng build --configuration=production` çalışıyor
- 8-10 yeni dosya (auth + core + design tokens)
- Manuel test: register → login → logout zinciri çalışıyor
- Git commit: `feat(frontend): initial Angular setup with design system and auth flow`

---

## DUR 14 — App Shell + Workspaces + Projects

### Hedef

Authenticated kullanıcı uygulamayı **navigasyon yapabiliyor**: workspace listeler, oluşturur, içine girer; project listeler, oluşturur.

### 1. App Shell Layout

#### 1.1 AppShellComponent

`src/app/layouts/app-shell/app-shell.component.ts`:

```typescript
@Component({
  standalone: true,
  imports: [RouterOutlet, SidebarComponent, TopBarComponent],
  template: `
    <div class="app-shell">
      <app-top-bar />
      <div class="app-body">
        <app-sidebar [collapsed]="sidebarCollapsed()" />
        <main class="app-main">
          <router-outlet />
        </main>
      </div>
    </div>
  `,
  styles: [`
    .app-shell { min-height: 100vh; display: flex; flex-direction: column; }
    .app-body { flex: 1; display: flex; }
    .app-main {
      flex: 1;
      padding: var(--space-8);
      max-width: 100%;
      overflow-x: auto;
    }
  `]
})
```

#### 1.2 TopBarComponent

- Sol: TaskNest logo (text)
- Orta: Workspace selector (dropdown)
- Sağ: NotificationBell, Avatar (dropdown menu: profile, settings, logout)
- Height: 56px
- Bottom border 1px

#### 1.3 SidebarComponent

```
Dashboard
─────────────
Çalışma Alanları
  > Engineering
    - Project A
    - Project B
  > Marketing
    - Project C
─────────────
Görevlerim
Bildirimler
─────────────
Üyeler          (Owner/Admin only)
Ayarlar
```

- Width: 240px (collapsed: 56px)
- Active route highlight: subtle background `--bg-subtle` + accent color
- Collapse toggle: button at bottom

### 2. Workspaces Feature

#### 2.1 WorkspacesService

```typescript
@Injectable({ providedIn: 'root' })
export class WorkspacesService {
  private _workspaces$ = new BehaviorSubject<Workspace[]>([]);
  readonly workspaces$ = this._workspaces$.asObservable();
  
  private _currentWorkspaceId$ = new BehaviorSubject<string | null>(null);
  readonly currentWorkspaceId$ = this._currentWorkspaceId$.asObservable();
  
  // CRUD methods: loadAll, loadOne, create, update, delete
  // Member methods: addMember, removeMember, updateMemberRole
}
```

#### 2.2 WorkspaceListPage

Route: `/workspaces`

- Grid of workspace cards (3 columns desktop, 1 mobile)
- Each card: name, description, member count, project count
- "+ Yeni Çalışma Alanı" button (top right)
- Empty state: "Henüz bir çalışma alanı yok"

#### 2.3 WorkspaceDetailPage

Route: `/workspaces/:workspaceId`

Tabs:
- **Projects** (default) — Liste of projects in workspace
- **Members** — workspace member listesi + add/remove (Admin only)
- **Settings** — Workspace name, description, color (Admin only)

Page header:
```
[Avatar/Color] Engineering              [+ Project] [⚙ Settings]
Backend team workspace · 5 members · 3 projects
```

#### 2.4 Create Workspace Modal

Triggered by "+ Yeni Çalışma Alanı" button. Material Dialog (CDK overlay).

Fields: name, description (optional), color (optional, hex picker).

### 3. Projects Feature

#### 3.1 ProjectsService

CRUD methods + member operations.

#### 3.2 ProjectCardComponent

In workspace detail page. Each project shown as a card:
```
┌──────────────────────────────────┐
│ [🚀] Q1 Backend Launch           │
│ Initial release of the API       │
│                                  │
│ 12 tasks · 4 completed           │
│ 3 boards · 5 members             │
│                                  │
│ Status: Active                   │
└──────────────────────────────────┘
```

Click → navigate to `/projects/:projectId`.

#### 3.3 ProjectDetailPage

Route: `/projects/:projectId`

Tabs:
- **Boards** — Liste of boards (each clickable → kanban view, DUR 15)
- **Members** — project members + roles
- **Settings** — project name, description, status, dates

#### 3.4 CreateProjectModal

Fields: name, description, color, icon (emoji input), workspaceId (preselected if in workspace context).

### 4. Dashboard

`src/app/features/dashboard/pages/dashboard.page.ts`:

```
Page header: "Merhaba, {firstName}"

Stats cards row (3 cards):
- My Open Tasks: count
- Upcoming Due Dates: count (next 7 days)
- Recent Activity: count (last 24h)

Sections:
- My Recent Tasks (list, 5 items, link to /tasks/my)
- Recent Activity Feed (last 10 activities)
- My Workspaces (cards, max 6, link to /workspaces)
```

Bu sayfa **API'den 3-4 ayrı endpoint** çağırır:
- GET /api/tasks/my-tasks?pageSize=5
- GET /api/activity/by-user/me?pageSize=10
- GET /api/workspaces

`forkJoin` ile paralel yükle.

### 5. Routing

```typescript
// features/workspaces/workspaces.routes.ts
export const WORKSPACE_ROUTES: Routes = [
  { path: '', loadComponent: () => import('./pages/workspace-list.page').then(m => m.WorkspaceListPage) },
  { path: ':workspaceId', loadComponent: () => import('./pages/workspace-detail.page').then(m => m.WorkspaceDetailPage) },
  { path: ':workspaceId/settings', loadComponent: () => import('./pages/workspace-settings.page').then(m => m.WorkspaceSettingsPage), canActivate: [workspaceAdminGuard] }
];
```

### 6. Shared Components

#### 6.1 AvatarComponent

```typescript
@Component({
  selector: 'tn-avatar',
  template: `
    @if (user(); as u) {
      <img [src]="u.avatarUrl" [alt]="u.firstName" class="avatar" [style.width.px]="size()" [style.height.px]="size()" />
    } @else {
      <div class="avatar-placeholder" [style.width.px]="size()" [style.height.px]="size()"></div>
    }
  `
})
export class AvatarComponent {
  user = input<{ avatarUrl: string; firstName: string; lastName: string } | null>(null);
  size = input<number>(32);
}
```

Border-radius: 50%, object-fit: cover.

#### 6.2 PageHeaderComponent

```typescript
@Component({
  selector: 'tn-page-header',
  template: `
    <div class="page-header">
      <div class="page-header-titles">
        <h1 class="page-title">{{ title() }}</h1>
        @if (subtitle()) {
          <p class="page-subtitle">{{ subtitle() }}</p>
        }
      </div>
      <div class="page-header-actions">
        <ng-content />
      </div>
    </div>
  `
})
```

#### 6.3 EmptyStateComponent

```typescript
@Component({
  selector: 'tn-empty-state',
  template: `
    <div class="empty-state">
      <lucide-icon [name]="icon()" [size]="40" class="empty-state-icon" />
      <h3 class="empty-state-title">{{ title() }}</h3>
      @if (description()) {
        <p class="empty-state-description">{{ description() }}</p>
      }
      <ng-content />
    </div>
  `
})
```

#### 6.4 ConfirmDialogComponent

`MatDialog` ile çağrılır, return Observable<boolean>.

```typescript
const ref = this.dialog.open(ConfirmDialogComponent, {
  data: { title: 'Workspace sil', message: 'Bu işlem geri alınamaz.', confirmText: 'Sil', danger: true }
});
ref.afterClosed().subscribe(confirmed => { if (confirmed) this.delete(); });
```

### 7. Workspace Switcher (Top Bar)

Top bar'da dropdown:
- Current workspace name
- Click → dropdown açılır, tüm workspace'ler listelenir
- Workspace'e tıkla → currentWorkspaceId$ güncellenir, sidebar yenilenir
- Alt seçenek: "+ Yeni Çalışma Alanı" → modal aç

### 8. DUR 14 Bitiş Teslim

- 15-20 yeni component/page
- Manuel testler:
  - Register → dashboard görünüyor
  - "+ Workspace" → modal → submit → liste güncel
  - Workspace'e tıkla → detail page
  - "+ Project" → modal → submit → project görünüyor
  - Sidebar'dan workspace switch → ana içerik değişiyor
- Git commits (anlamlı, conventional): min 3-4 commit

---

## DUR 15 — Boards + Kanban + Drag-Drop + SignalR

### Hedef

**Phase 5'in yıldız anı.** Kullanıcı board'a girer, kanban görür, task sürükler, başka tarayıcıda real-time görür.

### 1. BoardsService

```typescript
@Injectable({ providedIn: 'root' })
export class BoardsService {
  private _currentBoard$ = new BehaviorSubject<BoardFullDto | null>(null);
  readonly currentBoard$ = this._currentBoard$.asObservable();
  
  loadFull(boardId: string): Observable<BoardFullDto> {
    return this.http.get<BoardFullDto>(`${this.api.baseUrl}/api/boards/${boardId}/full`).pipe(
      tap(board => this._currentBoard$.next(board))
    );
  }
  
  // Local mutation methods (called by SignalR + optimistic updates)
  applyTaskMove(ev: TaskMovedEvent): void { /* ... */ }
  applyTaskCreated(task: TaskDto): void { /* ... */ }
  applyTaskUpdated(task: TaskDto): void { /* ... */ }
  applyTaskDeleted(taskId: string): void { /* ... */ }
  
  // API + optimistic
  moveTask(taskId: string, dto: MoveTaskDto): void {
    const snapshot = this._currentBoard$.value;
    // Optimistic update
    this.applyTaskMove({ taskId, ...dto, /* ... */ });
    
    this.http.patch(`${this.api.baseUrl}/api/tasks/${taskId}/move`, dto).subscribe({
      error: () => {
        // Rollback
        this._currentBoard$.next(snapshot);
        this.toast.error('Görev taşınamadı.');
      }
    });
  }
}
```

### 2. BoardPage

Route: `/boards/:boardId`

Full-screen layout (sidebar still visible):

```html
<tn-page-header [title]="board.name" [subtitle]="board.projectName">
  <button class="btn btn-secondary"><lucide-icon name="settings" /></button>
  <button class="btn btn-primary"><lucide-icon name="plus" /> Add list</button>
</tn-page-header>

<div cdkDropListGroup class="board-lists">
  @for (list of board.lists; track list.id) {
    <tn-board-list-column
      [list]="list"
      [connectedTo]="connectedLists()"
      (taskClick)="openTaskDetail($event)"
      (addTask)="onAddTask(list.id)"
    />
  }
</div>
```

`.board-lists`:
```scss
.board-lists {
  display: flex;
  gap: var(--space-4);
  overflow-x: auto;
  padding-bottom: var(--space-4);
  min-height: calc(100vh - 200px);
}
```

### 3. BoardListColumnComponent

```html
<div class="list-column" [attr.data-list-id]="list().id">
  <div class="list-header">
    <h3 class="list-title">{{ list().name }}</h3>
    <span class="badge">{{ list().tasks.length }}</span>
    <button class="btn-ghost btn-sm"><lucide-icon name="more-horizontal" /></button>
  </div>
  
  <div
    cdkDropList
    [id]="'list-' + list().id"
    [cdkDropListData]="list().tasks"
    [cdkDropListConnectedTo]="connectedTo()"
    (cdkDropListDropped)="onDrop($event)"
    class="list-tasks"
  >
    @for (task of list().tasks; track task.id) {
      <tn-task-card
        cdkDrag
        [task]="task"
        (click)="taskClick.emit(task.id)"
      />
    }
  </div>
  
  <button class="btn btn-ghost btn-sm add-task-btn" (click)="addTask.emit()">
    <lucide-icon name="plus" [size]="16" /> Add task
  </button>
</div>
```

Width: 280px, min-width: 280px (responsive olmaması için fixed).

### 4. TaskCardComponent

```html
<div class="task-card">
  @if (task().labels?.length) {
    <div class="task-labels">
      @for (label of task().labels; track label.id) {
        <span class="task-label" [style.background]="label.color">{{ label.name }}</span>
      }
    </div>
  }
  
  <h4 class="task-title">{{ task().title }}</h4>
  
  <div class="task-meta">
    @if (task().dueDate; as due) {
      <span class="task-due" [class.overdue]="isOverdue(due)">
        <lucide-icon name="calendar" [size]="12" />
        {{ due | date:'MMM d' }}
      </span>
    }
    @if (task().subtaskCount > 0) {
      <span class="task-subtasks">
        <lucide-icon name="check-square" [size]="12" />
        {{ task().completedSubtaskCount }}/{{ task().subtaskCount }}
      </span>
    }
    @if (task().commentCount > 0) {
      <span class="task-comments">
        <lucide-icon name="message-square" [size]="12" />
        {{ task().commentCount }}
      </span>
    }
    @if (task().assignee; as assignee) {
      <tn-avatar [user]="assignee" [size]="20" class="task-assignee" />
    }
  </div>
</div>
```

Hover: background subtle change, cursor: pointer.

### 5. Drag-Drop Logic (`FRONTEND_SPEC.md` Section 9)

Critical: optimistic update + API call + rollback on error.

```typescript
onDrop(event: CdkDragDrop<TaskDto[]>): void {
  const task = event.previousContainer.data[event.previousIndex];
  
  // Compute new position context
  const targetContainer = event.container.data;
  const newIndex = event.currentIndex;
  
  // Apply optimistic update via CDK
  if (event.previousContainer === event.container) {
    moveItemInArray(event.container.data, event.previousIndex, event.currentIndex);
  } else {
    transferArrayItem(event.previousContainer.data, event.container.data, event.previousIndex, event.currentIndex);
  }
  
  // Calculate afterTaskId / beforeTaskId
  const afterTaskId = newIndex > 0 ? targetContainer[newIndex - 1].id : null;
  const beforeTaskId = newIndex < targetContainer.length - 1 ? targetContainer[newIndex + 1].id : null;
  
  // Extract target listId from container's id
  const targetListId = event.container.id.replace('list-', '');
  
  // Fire API call
  this.boardsService.moveTask(task.id, {
    targetListId,
    afterTaskId,
    beforeTaskId
  });
}
```

### 6. SignalR Integration

#### 6.1 BoardRealtimeService

`FRONTEND_SPEC.md` Section 7'deki gibi tam implement.

#### 6.2 Board Page Lifecycle

```typescript
export class BoardPage implements OnInit, OnDestroy {
  private boardId = '';
  
  async ngOnInit() {
    this.boardId = this.route.snapshot.params['boardId'];
    
    // 1. Load board data
    this.boardsService.loadFull(this.boardId).subscribe();
    
    // 2. Connect SignalR
    await this.realtimeService.connect();
    await this.realtimeService.joinBoard(this.boardId);
    
    // 3. Subscribe to events
    this.realtimeService.taskMoved$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(ev => this.boardsService.applyTaskMove(ev));
    
    this.realtimeService.taskCreated$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(task => this.boardsService.applyTaskCreated(task));
    
    // ... other events
  }
  
  async ngOnDestroy() {
    await this.realtimeService.leaveBoard(this.boardId);
  }
}
```

### 7. AddTaskInline Component

Liste sonunda "+ Add task" butonu → tıkla → inline textarea + submit/cancel.

```html
@if (isAdding()) {
  <div class="add-task-inline">
    <textarea
      class="input"
      placeholder="Task title..."
      [(ngModel)]="title"
      (keydown.enter)="onSubmit()"
      (keydown.escape)="cancel()"
    ></textarea>
    <div class="add-task-actions">
      <button class="btn btn-primary btn-sm" (click)="onSubmit()">Ekle</button>
      <button class="btn btn-ghost btn-sm" (click)="cancel()">İptal</button>
    </div>
  </div>
} @else {
  <button class="btn btn-ghost btn-sm" (click)="startAdding()">
    <lucide-icon name="plus" [size]="16" /> Add task
  </button>
}
```

### 8. Board Presence (Bonus)

Top right of board: "X, Y are viewing" (UserJoinedBoard / UserLeftBoard events).

Stack of avatars, max 5 + "+N".

### 9. DUR 15 Bitiş Teslim

- BoardPage tam çalışıyor
- Drag-drop task taşıma çalışıyor (optimistic)
- İki tarayıcı pencerede aynı board aç → bir tarafta task taşı → diğer tarafta anında kay
- Add task inline çalışıyor
- Git commits

**Bu DUR sonu demo videosu çekmek için ideal nokta.** (Kaan istemese de hatırlatma niteliğinde not.)

---

## DUR 16 — Task Detail + Comments + Mentions + Notifications

### Hedef

Task'a tıklayınca detay modalı açılır. Yorum yapılır, @mention atılır. Notification bell çalışır.

### 1. TaskDetailDialog

Material Dialog (CDK overlay). Tam ekranın %80'i, scroll edilebilir.

Layout:
```
┌────────────────────────────────────────────────┐
│ Task Title                              [✕]    │
│ in Engineering > Backend > To Do               │
├─────────────────────────────────┬──────────────┤
│ Description (editable inline)   │ ASSIGNEE     │
│                                 │ [avatar]     │
│ ─────────────────────────────── │              │
│ Subtasks (4/8)                  │ DUE DATE     │
│ ☑ Setup database               │ Mar 15       │
│ ☑ Create migrations            │              │
│ ☐ Add seed data                │ PRIORITY     │
│ + Add subtask                   │ High         │
│                                 │              │
│ ─────────────────────────────── │ LABELS       │
│ Activity & Comments             │ [Bug] [API]  │
│ @ada deploy yapabilir misin?    │              │
│ [Ada] Tamam, akşam bakacağım    │ TIME         │
│                                 │ ⏱ 2h 30m     │
│ [Write a comment...]            │ [▶ Start]   │
│                                 │              │
│                                 │ ATTACHMENTS  │
│                                 │ + Upload     │
└─────────────────────────────────┴──────────────┘
```

### 2. Comment with Mention Input

`<tn-mention-input>` component (FRONTEND_SPEC Section 10).

- Textarea inside wrapper
- On `@` keypress: dropdown opens
- Filter project members by typed text
- Arrow keys navigate, Enter selects
- After insert: cursor goes after username

### 3. Subtask Inline Editing

- Checkbox + title
- Click title → editable
- Enter to save, Escape to cancel
- Position reorder via drag handle (Angular CDK)

### 4. Time Entry Widget

```
TIME TRACKING
2h 30m total
[▶ Start timer]  (or [⏸ Stop timer] if running)

Recent entries:
- 1h 15m  Today, started 10:30 AM  by Ada
- 1h 15m  Yesterday               by Bob
```

`Start` butonu → POST `/api/time-entries/start`, response'da entry id.
Bir timer running'ken `Start` başka task'tan tetiklenirse otomatik durdurur.

### 5. File Upload (Attachments)

Drag-drop area + button:
```
+ Click or drag files here
  (Max 25MB)
```

Multipart upload → POST `/api/attachments`. Progress bar (Angular HTTP `reportProgress: true`).

Sonra liste:
```
📎 design-mockup.png   2.4 MB   3 days ago
📎 spec.pdf            1.2 MB   1 week ago
```

Tıkla → SAS URL'i open in new tab.

### 6. NotificationsService

```typescript
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private _unreadCount$ = new BehaviorSubject<number>(0);
  readonly unreadCount$ = this._unreadCount$.asObservable();
  
  private _notifications$ = new BehaviorSubject<NotificationDto[]>([]);
  readonly notifications$ = this._notifications$.asObservable();
  
  // ... loadUnreadCount, loadAll, markRead, markAllRead, delete
  
  startPolling(): void {
    interval(60_000).pipe(
      switchMap(() => this.loadUnreadCount())
    ).subscribe();
  }
}
```

### 7. NotificationBell

Top bar. Click → dropdown panel. Last 10 notifications + "View all" link.

Each notification clickable → mark read + navigate to relevant page (task, project).

### 8. NotificationsPage

Route: `/notifications`

Full list, paginated. Filters: All / Unread.

### 9. Task Form Page (Standalone Edit)

Route: `/tasks/:taskId`

For direct URL access (e.g., from notification link). Same content as dialog but as full page.

### 10. DUR 16 Bitiş Teslim

- Task detail modal tam çalışıyor (description edit, subtasks, comments, time, attachments)
- Mention input çalışıyor (Turkish karakter normalize ile)
- Notification bell + dropdown + mark read
- Activity feed dashboard'da
- Git commits

---

## DUR 17 — Polish + Members + Settings + Deploy Hazırlık

### Hedef

Kalan sayfalar: member management, settings, my tasks. Polish: loading states, error states, empty states.

### 1. Members Feature

#### 1.1 MembersListPage

Route: `/members` (Owner/Admin only)

Tabs:
- **Active Members** — list of users in tenant
- **Pending Invitations** — list of unaccepted invitations + resend/cancel

Actions per member:
- Change role (Owner/Admin only)
- Deactivate (Owner only)
- Remove from tenant (Owner only)

Last Owner protection enforced at API level → show toast on 422.

#### 1.2 InviteMemberPage

Route: `/members/invite`

Form: email, firstName, lastName, tenantRole (Admin/Member dropdown — Owner yasak)

Submit → POST `/api/users/invite` → response'da rawToken.

Result page:
```
✓ Davet gönderildi

Aşağıdaki bağlantıyı kullanıcıyla paylaşın:
http://localhost:4200/auth/accept-invitation/{rawToken}
[Copy link]
```

(Phase 6'da email entegrasyonu gelince bu sayfa basitleşir.)

### 2. My Tasks Page

Route: `/tasks/my`

Filters: Status (Open/Completed/All), Project, Priority, Due Date Range, Label

Table view (not kanban):
```
┌────────────────────────────────────────────────────────────┐
│ ☐ Task title              Project      Priority   Due Date │
├────────────────────────────────────────────────────────────┤
│ ☐ Setup database          Backend      High       Mar 15   │
│ ☑ Create migrations       Backend      Med        Mar 10   │
└────────────────────────────────────────────────────────────┘
```

Pagination: 20 per page.

### 3. Settings Page

Route: `/settings`

Sections:
- **Profile** — firstName, lastName, phone, avatar URL (gravatar, read-only)
- **Password** — change password form
- **Tenant** (Owner only) — company name, slug (read-only), plan
- **Danger Zone** — delete account (placeholder, Phase 6)

### 4. Polish Items

#### 4.1 Loading States

Replace any "loading..." text with skeleton placeholders.

- Workspace list → grid of skeleton cards
- Board → skeleton lists with skeleton cards
- Task detail → skeleton blocks

#### 4.2 Empty States

Every list page needs an empty state:
- No workspaces → "Henüz çalışma alanı oluşturmadın" + create button
- No projects → "Bu workspace'te proje yok" + create button
- No tasks → "Atanmış görevin yok"
- No notifications → "Henüz bildirim yok"

#### 4.3 Error Boundaries

Global error catch in app.component. If service fails, show fallback UI.

#### 4.4 Form Validation Messages

Audit all forms: every field has helpful error message in Turkish.

### 5. Production Build Config

`angular.json`:
- Production build optimizations
- Source maps disabled for prod
- Output hashing
- Budgets configured

```bash
ng build --configuration=production
# Output: dist/tasknest-web/browser
```

### 6. Deploy Preparation

`README.md` Frontend section:

```markdown
## Frontend (Angular 18)

cd tasknest-web
npm install
ng serve  # dev, port 4200

# Build for production
ng build --configuration=production
# Static files in dist/tasknest-web/browser
```

Deploy targets (for next phase):
- Azure Static Web Apps (free, recommended)
- Vercel
- Netlify

### 7. DUR 17 Bitiş Teslim

- Tüm pages tamamlandı
- Loading + Empty + Error states her yerde
- `ng build --configuration=production` çalışıyor
- README güncel
- Git commit: `feat(frontend): complete Phase 5 — Angular MVP`

### 8. Phase 5 BİTİŞ ÖZETİ

- ~100+ Angular dosya
- ~8000-10000 satır TypeScript + HTML + SCSS
- 30+ page/component
- Full CRUD UI: workspaces, projects, boards, tasks, members, settings
- Real-time SignalR
- Drag-drop kanban
- @mention input
- Notification bell + polling
- File upload
- Time tracking UI

---

## Genel Notlar

### Anti-AI-Looking Checklist (Her DUR Sonu Kontrol)

- [ ] Hiçbir gradient kullanılmadı (`linear-gradient` yok)
- [ ] Hiçbir glassmorphism (`backdrop-filter: blur` yok)
- [ ] Glow / floating shadow yok (sadece modal/dropdown shadow OK)
- [ ] 2'den fazla accent renk yok (sadece blue-600)
- [ ] Emoji minimum (1-2 anlamlı yerde)
- [ ] Animation 200ms üstü yok (drag-drop hariç)
- [ ] Hover state subtil (background change only)
- [ ] Font weight 400/500/600 dışında yok
- [ ] Border radius tutarlı (6px her yerde, modal 8px)
- [ ] AI-generated illüstrasyon / stok görsel yok

### Common Pitfalls

1. **Memory leaks:** Her subscribe için `takeUntilDestroyed(destroyRef)` veya `async` pipe
2. **Optimistic update rollback:** Her optimistic update için snapshot al, error'da geri al
3. **SignalR reconnect:** `withAutomaticReconnect` kullan, custom reconnect logic yazma
4. **Form: backend validation:** API 400 dönerse field-level error'ları forma yansıt
5. **Color contrast:** Slate-400 üzerine slate-400 yazma — okunmaz
6. **Z-index battles:** Modal > Dropdown > Tooltip > Page (variables tanımla, magic number'lar yok)

### Frontend Mülakat Soruları (Hazırlık)

Phase 5 sonu Kaan bu soruları yanıtlayabilmeli:

- "Standalone components nedir, neden tercih ettin?"
- "Signal vs BehaviorSubject — ne zaman hangisini kullanırsın?"
- "Optimistic update nedir, neden gerekli?"
- "SignalR'da reconnect stratejisi nasıl?"
- "Reactive Forms vs Template Driven — neden Reactive?"
- "OnPush change detection nedir?"
- "takeUntilDestroyed niye lazım?"
- "HTTP interceptor ile auth nasıl yapılır?"
- "Lazy loading routes — bundle size'a etkisi?"
- "CDK Drag-Drop nasıl çalışır?"

---

## Companion Documents

- `FRONTEND_SPEC.md` — Bu doküman ile birlikte oku (mimari + örnekler)
- `DESIGN_SYSTEM.md` — Görsel kararlar, anti-pattern listesi

Her DUR başında Cline bu 3 dosyayı (önemli kısımları) referans alır.
