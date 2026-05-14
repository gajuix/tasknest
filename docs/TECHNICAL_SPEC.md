# TaskNest — Technical Specification

> **Bu doküman bir AI assistant (Claude API üzerinden VS Code) tarafından projeyi sıfırdan uygulamak için yazılmıştır.**
> Tüm kararlar verilmiş, varsayım yapılması beklenen yer yoktur. Belirsizlik bulursan implement etmeden önce sor.

**Version:** 1.0.0 (MVP)
**Last Updated:** 2026-05-12
**Target:** Production-ready MVP, deployable to Azure App Service.

---

## 1. Project Overview

### 1.1 What we are building
A multi-tenant SaaS project management tool for small-to-medium teams (5-50 people). Think a simpler, focused version of Jira/Asana/ClickUp. Each company (tenant) creates workspaces, projects, kanban boards, and tasks. Teams collaborate in real-time with drag-and-drop kanban, mentions, comments, activity feed, and time tracking.

### 1.2 Core Concepts (Hierarchy)
```
Tenant (Company)
  └─ Workspaces (departments, e.g., "Engineering", "Marketing")
       └─ Projects (e.g., "Q1 Product Launch")
            └─ Boards (kanban views, e.g., "Sprint 3")
                 └─ Lists (columns: To Do, In Progress, Done)
                      └─ Tasks (the actual work items)
                           ├─ Subtasks (checklist items)
                           ├─ Comments
                           ├─ Attachments
                           └─ Time Entries
```

### 1.3 Non-functional requirements
- **Tenant isolation:** Strict. A user from Tenant A must NEVER see Tenant B data.
- **Real-time:** Task moves, status changes, and comments propagate to all viewers within 1 second.
- **Security:** OWASP Top 10 compliance. JWT, BCrypt, parameterized queries.
- **Performance:** API endpoints < 300ms p95. Real-time message delivery < 500ms.
- **Scalability:** Horizontally scalable web tier. SignalR scale-out via Redis backplane (V2; MVP single-instance).
- **Test coverage:** Service layer ≥ 80%, critical flows (auth, task move, tenant isolation) ≥ 95%.

### 1.4 Out of scope for MVP
- Mobile app
- Email-to-task integration
- GitHub/GitLab integration
- Custom fields per task
- Recurring tasks
- Multi-language UI (Turkish only for MVP)
- Calendar/Gantt view (only Kanban + List view)
- Subscription billing (free tier only, all features unlocked, mocked plan)

---

## 2. Solution Structure

### 2.1 Solution layout (must follow exactly)

```
tasknest/
├── src/
│   ├── TaskNest.Api/                     # ASP.NET Core 8 Web API (entry point)
│   ├── TaskNest.Application/             # Business logic, services, DTOs
│   ├── TaskNest.Core/                    # Domain entities, interfaces, exceptions
│   └── TaskNest.Infrastructure/          # EF Core, repositories, external services, SignalR hubs
├── tests/
│   └── TaskNest.Tests/                   # xUnit unit + integration tests
├── tasknest-web/                         # Angular 18 frontend (separate folder)
├── docs/
│   ├── database-schema.md
│   └── api-reference.md
├── docker-compose.yml
├── .github/workflows/ci.yml
├── .gitignore
├── README.md
└── TaskNest.sln
```

### 2.2 Dependency direction (DO NOT VIOLATE)

```
Api  ──depends on──>  Application + Infrastructure
                            │
                            ▼
                          Core (no dependencies — pure domain)

Infrastructure  ──depends on──>  Application + Core
Application     ──depends on──>  Core only
Core            ──depends on──>  NOTHING
```

**Rules:**
- `Core` MUST NOT reference EF Core, ASP.NET, or any infrastructure package.
- `Application` MUST NOT reference EF Core directly.
- `Api` MUST NOT call repositories directly — only services.
- SignalR Hubs live in `TaskNest.Api` (because they need direct HTTP/WebSocket context); but their interfaces and DTOs live in `TaskNest.Application`.

### 2.3 NuGet packages (versions are mandatory)

**TaskNest.Api:**
- `Microsoft.AspNetCore.Authentication.JwtBearer` (8.0.x)
- `Microsoft.AspNetCore.SignalR` (built-in with ASP.NET Core 8)
- `Swashbuckle.AspNetCore` (6.5.x)
- `Serilog.AspNetCore` (8.0.x)
- `Hangfire.AspNetCore` (1.8.x)
- `Hangfire.SqlServer` (1.8.x)
- `AspNetCoreRateLimit` (5.0.x)

**TaskNest.Application:**
- `AutoMapper.Extensions.Microsoft.DependencyInjection` (12.0.x)
- `FluentValidation.DependencyInjectionExtensions` (11.9.x)
- `BCrypt.Net-Next` (4.0.x)

**TaskNest.Infrastructure:**
- `Microsoft.EntityFrameworkCore.SqlServer` (8.0.x)
- `Microsoft.EntityFrameworkCore.Design` (8.0.x)
- `Microsoft.EntityFrameworkCore.Tools` (8.0.x)
- `Azure.Storage.Blobs` (12.x)  — for file attachments
- `MailKit` (4.x) — for emails

**TaskNest.Core:**
- NONE (zero dependencies)

**TaskNest.Tests:**
- `xunit` (2.6.x)
- `xunit.runner.visualstudio` (2.5.x)
- `Moq` (4.20.x)
- `FluentAssertions` (6.12.x)
- `Microsoft.AspNetCore.Mvc.Testing` (8.0.x)
- `Microsoft.EntityFrameworkCore.InMemory` (8.0.x)

---

## 3. Layering & Patterns

### 3.1 Controller → Service → Repository

Same rules as Randevulu / standard clean architecture:

**Controller responsibilities (Api layer):**
- Receive HTTP request, validate model binding
- Extract user context (UserId, TenantId, Role)
- Call ONE service method
- Map service result to HTTP response
- NO business logic; NO direct DbContext access

**Service responsibilities (Application layer):**
- Orchestrate business logic
- Validate business rules
- Call repositories
- Throw domain-specific exceptions
- Return DTOs (never entities)

**Repository responsibilities (Infrastructure layer):**
- CRUD operations against EF Core
- Return entities (not DTOs)
- Encapsulate query logic

### 3.2 Generic Repository Pattern

Same as Randevulu — `IGenericRepository<T> where T : BaseEntity` with: GetByIdAsync, GetAllAsync, FindAsync, FirstOrDefaultAsync, AnyAsync, CountAsync, AddAsync, Update, Remove (soft), HardRemove, Query.

Specific repositories extend only when extra methods needed:
- `IUserRepository : IGenericRepository<User>` — `GetByEmailAsync`, `GetByEmailWithTenantAsync`
- `ITaskRepository : IGenericRepository<TaskItem>` — `GetByListAsync`, `GetWithDetailsAsync`, `ReorderInListAsync`
- `IBoardRepository : IGenericRepository<Board>` — `GetWithListsAndTasksAsync`
- `IProjectRepository : IGenericRepository<Project>` — `GetByWorkspaceAsync`, `GetMembersAsync`
- `ITenantRepository : IGenericRepository<Tenant>` — `GetBySlugAsync`
- `INotificationRepository : IGenericRepository<Notification>` — `GetUnreadByUserAsync`, `MarkAllAsReadAsync`

### 3.3 Unit of Work
Same as Randevulu: `IUnitOfWork` with SaveChangesAsync, BeginTransactionAsync, CommitAsync, RollbackAsync.

### 3.4 DTO mapping
Use AutoMapper. Mapping profiles in `TaskNest.Application/Mappings/`. Entities NEVER leave Application layer.

---

## 4. Multi-Tenancy

### 4.1 Strategy
**Shared Database, Shared Schema** with `TenantId` column on every tenant-scoped table.

### 4.2 Tenant Resolution

```csharp
public interface ITenantProvider
{
    Guid? TenantId { get; }
    void SetTenant(Guid tenantId);
    bool IsAnonymous { get; }
}
```

- Scoped lifetime.
- `TenantResolutionMiddleware` runs AFTER authentication middleware:
  - JWT-authenticated: reads `tenant_id` claim → `SetTenant`.
  - Public/anonymous endpoints (signup, login, public task share via UUID): no tenant set.

### 4.3 Global Query Filter

EF Core has the **single HasQueryFilter** limitation. Apply a **combined filter** to each tenant-scoped entity:

```csharp
mb.Entity<T>().HasQueryFilter(e =>
    !e.IsDeleted &&
    (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));
```

For non-tenant-scoped entities (Tenant itself, InvitationToken), apply soft-delete filter only.

### 4.4 Tenant-Scoped vs Not

**Tenant-scoped (implement `ITenantScoped`):**
User, Workspace, WorkspaceMember, Project, ProjectMember, Board, List, TaskItem, Subtask, Comment, Attachment, TimeEntry, Label, TaskLabel, Notification, ActivityLog, RefreshToken

**NOT tenant-scoped:**
Tenant, InvitationToken (resolved before user exists in tenant)

### 4.5 Cross-Tenant Attack Prevention
- Global query filter is first line of defense.
- Resource-based authorization at service layer for explicit checks.
- When user requests a resource that belongs to another tenant, return **404** (not 403) to avoid leaking existence.
- Every endpoint has an integration test verifying Tenant A → Tenant B's resource → 404.

---

## 5. Authentication & Authorization

### 5.1 Roles

**Tenant-level roles:**
```csharp
public static class TenantRoles
{
    public const string Owner = "Owner";       // Created at registration, full access
    public const string Admin = "Admin";       // Manage members, billing
    public const string Member = "Member";     // Default role for new members
}
```

**Workspace/Project-level membership roles** (separate from tenant role):
```csharp
public static class MembershipRoles
{
    public const string Admin = "Admin";       // Manage workspace/project settings + members
    public const string Member = "Member";     // Read/write tasks
    public const string Viewer = "Viewer";     // Read-only
}
```

**Key concept:** A user is a member of a Tenant (with TenantRole), and separately a member of specific Workspaces and Projects within that tenant (with MembershipRole). Access to a project requires either: (a) being Admin/Owner at tenant level, OR (b) being a member of the project (or its parent workspace).

### 5.2 JWT Claims
```
sub        : User.Id (Guid)
email      : User.Email
tenant_id  : User.TenantId (Guid)
role       : User.TenantRole (string: Owner/Admin/Member)
jti        : random Guid
iat        : issued at
exp        : expiration (1 hour access, 14 days refresh)
```

Note: Workspace/project memberships are NOT in JWT (would bloat token). They are checked by service layer per-request.

### 5.3 Token Flow

**Login → Refresh → Logout** flow identical to standard JWT pattern:
- Access token (1h): signed JWT, sent on every API call.
- Refresh token (14d): random 32 bytes, base64url-encoded; stored hashed (SHA256) in DB.
- On refresh: rotate (old token revoked, new pair issued).
- On logout: revoke all refresh tokens for user.

### 5.4 Password Rules
- Min 8 chars
- 1 uppercase, 1 lowercase, 1 digit
- BCrypt work factor 11

### 5.5 Tenant Registration (Sign-up)

`POST /api/auth/register-tenant`:
```json
{
  "companyName": "Acme Inc",
  "slug": "acme",
  "ownerEmail": "founder@acme.com",
  "ownerPassword": "Strong123",
  "ownerFirstName": "Ada",
  "ownerLastName": "Lovelace"
}
```

Logic (in single transaction):
1. Validate slug uniqueness + format.
2. Validate email globally unique.
3. Create Tenant.
4. Create User with TenantRole=Owner.
5. Create default Workspace named "{CompanyName}" with Owner as Admin member.
6. Create default Project "Welcome to TaskNest" inside default workspace.
7. Create default Board "My First Board" with 3 lists: "To Do", "In Progress", "Done".
8. Create sample tasks (3 tasks distributed across lists) for onboarding.
9. Return tenant + user + auto-login tokens.

### 5.6 Team Invitation Flow

1. Tenant Owner/Admin → `POST /api/users/invite` with email, firstName, lastName, tenantRole.
2. System creates `InvitationToken` (raw token only sent in email, hash stored).
3. Invitee clicks link → frontend calls `GET /api/auth/invitation/{token}` → fetches details.
4. Invitee submits password → `POST /api/auth/accept-invitation`.
5. User created with tenant role. Optionally auto-added to workspaces if invitation specifies them (MVP: not added; admin adds manually).

### 5.7 Workspace/Project Membership

- Tenant Owner can manage all workspaces and projects.
- Workspace Admin can manage own workspace and its projects.
- Project Admin can manage own project's members.
- Endpoints check membership via `IAuthorizationService` calls in service layer.

---

## 6. Real-Time Layer (SignalR)

### 6.1 Hub Structure

**One hub:** `BoardHub` at `/hubs/board`.

**Groups:** Clients join groups by board ID: `board:{boardId}`.

**Authorization:** Hub requires authenticated user; verify user has access to the board they're joining.

### 6.2 Client → Server Methods

```csharp
public interface IBoardHubClient
{
    Task JoinBoard(Guid boardId);       // Subscribe to board events
    Task LeaveBoard(Guid boardId);      // Unsubscribe
}
```

### 6.3 Server → Client Events

```csharp
public interface IBoardHubServer
{
    Task TaskCreated(TaskDto task);
    Task TaskUpdated(TaskDto task);
    Task TaskMoved(TaskMovedEvent ev);          // listId, newPosition, movedByUserName
    Task TaskDeleted(Guid taskId);
    Task ListCreated(ListDto list);
    Task ListUpdated(ListDto list);
    Task ListDeleted(Guid listId);
    Task ListsReordered(IReadOnlyList<Guid> orderedListIds);
    Task CommentAdded(CommentDto comment);
    Task UserJoinedBoard(BoardPresenceDto presence);  // For "X is viewing this board" UI
    Task UserLeftBoard(Guid userId);
}
```

### 6.4 Broadcasting Pattern

Service methods that mutate board state inject `IHubContext<BoardHub>`. After successful DB save, broadcast event:

```csharp
await _hub.Clients.Group($"board:{boardId}").TaskMoved(new TaskMovedEvent { ... });
```

### 6.5 Connection Lifecycle

- Client connects with JWT in query string or header.
- Client calls `JoinBoard(boardId)` after navigating to a board page.
- Hub verifies user has access to that board.
- On navigation away: client calls `LeaveBoard`.
- On disconnect: SignalR removes from all groups automatically.

---

## 7. Data Model

See `ENTITIES.md` for complete entity definitions. Summary:

| Entity | Tenant-scoped | Purpose |
|---|---|---|
| Tenant | NO | The company |
| User | YES | Tenant members |
| Workspace | YES | Logical grouping of projects |
| WorkspaceMember | YES | User-to-workspace with role |
| Project | YES | Top-level work container |
| ProjectMember | YES | User-to-project with role |
| Board | YES | Kanban view of a project |
| List | YES | Column in a board (To Do, etc.) |
| TaskItem | YES | The work item |
| Subtask | YES | Checklist item under a task |
| Comment | YES | Discussion on a task |
| Attachment | YES | File on a task |
| TimeEntry | YES | Time tracking per task per user |
| Label | YES | Tags applied to tasks |
| TaskLabel | YES | Task-to-label join |
| Notification | YES | In-app notifications (mentions, assignments) |
| ActivityLog | YES | Audit feed |
| RefreshToken | YES (by user) | Auth refresh tokens |
| InvitationToken | NO | Pending invitations |

---

## 8. API Surface

See `API_CONTRACTS.md` for complete endpoint specifications. High-level grouping:

| Controller | Base Route | Purpose |
|---|---|---|
| AuthController | `/api/auth` | Login, register, refresh, invitations |
| TenantController | `/api/tenants/me` | Manage current tenant |
| UserController | `/api/users` | Tenant member management |
| WorkspaceController | `/api/workspaces` | Workspaces CRUD + members |
| ProjectController | `/api/projects` | Projects CRUD + members |
| BoardController | `/api/boards` | Boards + lists |
| ListController | `/api/lists` | Lists CRUD + reorder |
| TaskController | `/api/tasks` | Tasks CRUD + move + assign |
| SubtaskController | `/api/subtasks` | Subtasks (nested under tasks) |
| CommentController | `/api/comments` | Comments + mentions |
| AttachmentController | `/api/attachments` | File upload/download |
| TimeEntryController | `/api/time-entries` | Time tracking |
| LabelController | `/api/labels` | Labels CRUD |
| NotificationController | `/api/notifications` | Bell icon, mark read |
| DashboardController | `/api/dashboard` | Stats, burndown, my-tasks |
| ActivityController | `/api/activity` | Activity feed |

---

## 9. Business Rules (Critical Logic)

### 9.1 Task Position Ordering

Tasks have a `Position` field (decimal) for ordering within a list. When user drags a task between two existing tasks, new position = average of neighbors:

```
task A: pos 100.0
task B: pos 200.0
[drop here] → new task pos = 150.0
```

When inserting at top: new pos = first_pos / 2.
When inserting at bottom: new pos = last_pos + 100.
When list empty: new pos = 100.0.

**Position rebalance:** When gap between two adjacent tasks falls below 0.001, trigger a background job to renumber all tasks in that list with clean integer positions (100, 200, 300...).

Lists also use this same Position pattern for column ordering within a board.

### 9.2 Task Move Semantics

`PATCH /api/tasks/{id}/move`:
- May change `listId` (move to different column)
- May change `position` (reorder within column)
- May change both (drag across columns)
- Validates target list belongs to same board as task.
- Recomputes position based on `afterTaskId` or `beforeTaskId` provided by client.
- Broadcasts `TaskMoved` event via SignalR.

### 9.3 Mentions

When creating/editing a comment containing `@username` (or `@firstname.lastname`):
1. Parse mentions from text using regex.
2. Resolve each to User by username/email.
3. For each mention, create a `Notification` (type=Mention, link to task).
4. Send email to mentioned user (async via Hangfire) if user has email notifications enabled.
5. Broadcast `CommentAdded` via SignalR.

### 9.4 Activity Log

Every state-changing operation creates an `ActivityLog` entry:
- Task created, updated, moved, assigned, status changed, completed, deleted
- Comment added/deleted
- Member added/removed from project/workspace
- Board/list created/deleted

Fields: `ActorUserId`, `Action` (enum), `EntityType`, `EntityId`, `ContextProjectId`, `Metadata` (JSON), `CreatedAt`.

Service layer wraps mutations to also write ActivityLog. Use a decorator or explicit calls (MVP: explicit calls).

### 9.5 Assignment

Tasks can be assigned to **one user** (MVP — multi-assignee in V2). When assigned:
- Update `TaskItem.AssigneeUserId`.
- Create notification (type=Assigned) for the assignee.
- Log activity.
- Broadcast `TaskUpdated`.

### 9.6 Time Tracking

Time entries are simple: `UserId`, `TaskId`, `StartedAt`, `EndedAt` (nullable while running), `DurationSeconds` (computed when ended).

- User can have ONE running timer at a time (across all tasks). Starting a new timer auto-stops the running one.
- `POST /api/time-entries/start` creates entry, auto-stops any running.
- `POST /api/time-entries/{id}/stop` sets `EndedAt`, computes duration.
- Total time on task = SUM(DurationSeconds) of all entries on that task.

### 9.7 Attachments

- Max file size: 25 MB.
- Allowed types: images (jpg, png, gif, webp), documents (pdf, docx, xlsx, txt), archives (zip).
- Storage: Azure Blob Storage. Path: `{tenantId}/{taskId}/{guid}-{filename}`.
- Generate SAS URL with 1-hour expiry for downloads.
- Soft-delete the metadata; periodic Hangfire job purges blobs older than 30 days.

### 9.8 Notification Types

```csharp
public enum NotificationType
{
    Mention = 0,
    Assigned = 1,
    Unassigned = 2,
    TaskDueSoon = 3,
    TaskOverdue = 4,
    CommentReply = 5,
    AddedToProject = 6,
    AddedToWorkspace = 7,
}
```

Background job (Hangfire daily at 8:00 AM tenant timezone): scan for tasks due in 24h or overdue → create notifications.

---

## 10. Validation Rules

Use FluentValidation. Auto-registered via DI. Validators live in `TaskNest.Application/Validators/`.

See `API_CONTRACTS.md` for per-DTO rules.

**Global rules:**
- All string fields trimmed before validation.
- Email: built-in `EmailAddress()` + max 200 chars.
- All Guid fields: `NotEqual(Guid.Empty)`.
- DateTime fields: UTC; reject if `Kind == Local` (force frontend to send UTC).
- Position fields: decimal, ≥ 0.
- All `*Name` fields: trim + min 1 char + max 100 chars unless otherwise specified.

---

## 11. Error Handling

Same exception hierarchy as Randevulu pattern:

```csharp
public abstract class DomainException : Exception
{
    public abstract int StatusCode { get; }
    public abstract string ErrorCode { get; }
}

// 400 — ValidationException (with field-level errors dictionary)
// 401 — UnauthorizedException
// 403 — ForbiddenException
// 404 — EntityNotFoundException
// 409 — ConflictException, DuplicateEmailException, DuplicateSlugException
// 422 — BusinessRuleException (e.g., "cannot delete last owner")
```

Global exception middleware translates these to HTTP responses. Validation errors include field-keyed dictionary.

Error response format:
```json
{
  "errorCode": "TASK_NOT_FOUND",
  "message": "Görev bulunamadı.",
  "errors": null,
  "traceId": "00-abc..."
}
```

---

## 12. Logging

- **Serilog** with Console (Dev) and File (Production, rolling daily, 30-day retention).
- Min level: Information. `Microsoft.*` = Warning.
- Enrichers: MachineName, ThreadId, CorrelationId.
- Log every API request (start + complete with duration).
- Log auth events (login, refresh, logout, register).
- Log business events at Information level.
- Log SignalR connection lifecycle at Information.
- NEVER log passwords, tokens, attachment contents.

---

## 13. Configuration

### 13.1 appsettings structure

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "...",
    "Hangfire": "..."
  },
  "Jwt": {
    "Issuer": "TaskNest",
    "Audience": "TaskNest.Api",
    "SecretKey": "SET_VIA_USER_SECRETS",
    "AccessTokenMinutes": 60,
    "RefreshTokenDays": 14
  },
  "Email": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "SET_VIA_USER_SECRETS",
    "Password": "SET_VIA_USER_SECRETS",
    "FromAddress": "noreply@tasknest.app",
    "FromName": "TaskNest"
  },
  "AzureStorage": {
    "ConnectionString": "SET_VIA_USER_SECRETS",
    "ContainerName": "attachments"
  },
  "App": {
    "FrontendUrl": "http://localhost:4200",
    "MaxAttachmentSizeBytes": 26214400
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:4200"]
  },
  "RateLimit": {
    "AnonymousRequestsPerMinute": 20,
    "AuthenticatedRequestsPerMinute": 300
  }
}
```

### 13.2 Secrets via User Secrets in dev, Azure Key Vault in prod.

### 13.3 EF Core migrations command
```bash
dotnet ef migrations add InitialCreate -p src/TaskNest.Infrastructure -s src/TaskNest.Api
dotnet ef database update -p src/TaskNest.Infrastructure -s src/TaskNest.Api
```

---

## 14. Testing Strategy

### 14.1 Unit tests (services)
- One test class per service.
- Mock repository interfaces with Moq.
- Each public method: happy path + 1-2 failure paths + edge cases.
- Use FluentAssertions.

**Required tests (minimum):**
- `AuthService`: register happy path, duplicate email, login wrong password, refresh expired.
- `TaskService`: create, move within list, move across lists, position calculation edge cases.
- `BoardService`: cross-tenant access returns 404, list reorder.
- `ProjectService`: member added, member removed cannot access.
- `TimeEntryService`: starting timer auto-stops running one.
- `NotificationService`: mention parsing creates notifications.

### 14.2 Integration tests
- `WebApplicationFactory<Program>` with EF Core InMemory.
- Verify tenant isolation on at least 5 critical endpoints.
- Verify SignalR hub connection requires auth.

### 14.3 Test data
`TestDataBuilder` helper to seed tenants/users/workspaces with sensible defaults.

---

## 15. Implementation Order (CRITICAL)

### Phase 1: Foundation (Week 1)
1. Solution + projects + NuGet + references.
2. `BaseEntity`, `ITenantScoped`, all 18 entities + enums.
3. `TaskNestDbContext` with all DbSets, configurations, query filters.
4. Initial migration. Verify schema.
5. `ITenantProvider`, `TenantProvider`, `TenantResolutionMiddleware`.
6. Generic repository + UoW + specific repositories.
7. JWT config in Program.cs.
8. `AuthService` (register, login, refresh, logout, invitation accept).
9. `AuthController` + integration tests.

**Phase 1 done when:** Register tenant → JWT → access protected endpoint.

### Phase 2: Core Hierarchy (Week 2)
10. `WorkspaceService` + `WorkspaceController` (CRUD + members).
11. `ProjectService` + `ProjectController` (CRUD + members).
12. `BoardService` + `BoardController` (CRUD).
13. `ListService` + `ListController` (CRUD + reorder).
14. `LabelService` + `LabelController`.
15. `UserService` + `UserController` (invite, list, remove).

**Phase 2 done when:** Owner can create workspaces, projects, boards with lists; invite members; assign roles.

### Phase 3: Tasks + Real-Time (Week 3)
16. `TaskService` + `TaskController` (CRUD, assign, label, position calc).
17. `SubtaskService` + `SubtaskController`.
18. `CommentService` + `CommentController` (with mention parsing).
19. `BoardHub` (SignalR) + integration with TaskService/CommentService.
20. `AttachmentService` + `AttachmentController` (Azure Blob).
21. `TimeEntryService` + `TimeEntryController`.
22. `ActivityLogService` (write activity from other services).

**Phase 3 done when:** Two users on same board see real-time updates when tasks move; comments with @mentions create notifications.

### Phase 4: Notifications + Dashboard + Polish (Week 4)
23. `NotificationService` + `NotificationController` (CRUD, mark read).
24. Hangfire setup + daily due-soon/overdue scanner.
25. Email notifications (MailKit).
26. `DashboardService` + `DashboardController` (my tasks, stats, recent activity).
27. `ActivityController` (feed endpoint).
28. Global exception middleware.
29. Rate limiting.
30. Serilog request logging.
31. Swagger polish.
32. Docker + docker-compose.
33. GitHub Actions CI.
34. Azure deployment.

---

## 16. Coding Standards

- **C#:** PascalCase types/methods/properties, camelCase locals, `_camelCase` private fields.
- **Async methods:** Always `Async` suffix.
- **Files:** One public type per file.
- **File-scoped namespaces.**
- **Nullable reference types** enabled.
- **Implicit usings** enabled.
- **Treat warnings as errors** in build.
- **CancellationToken** on every async method.
- **No `.Result` or `.Wait()`** — always await.
- **No `[Serializable]`** attribute on exceptions (.NET 8 obsolete).

### Comments policy (per user preference)
- Code identifiers, namespaces, types, methods: **English**.
- XML doc comments on public APIs: **Turkish**.
- Inline comments explaining "why": **Turkish**.

---

## 17. Git Workflow

- `main` protected, deployable.
- Feature branches: `feature/<description>`.
- Conventional commits: `feat(scope):`, `fix(scope):`, `chore:`, `refactor:`, `test:`, `docs:`.
- All tests pass + no warnings before merge.

---

## 18. Frontend (Angular) Overview

Frontend gets its own spec in `tasknest-web/SPEC.md` later. High-level:

- **Angular 18 standalone components.**
- **Folder structure:** `core/` (services, guards, interceptors), `shared/` (UI components), `features/` (auth, dashboard, workspaces, projects, boards, settings).
- **State management:** RxJS BehaviorSubject per feature service. NgRx considered for V2.
- **UI library:** Angular Material 18.
- **Drag-and-drop:** Angular CDK Drag-Drop.
- **Real-time:** `@microsoft/signalr` package, wrapped in `BoardRealtimeService`.
- **Charts:** Chart.js v4.

Phase order: Auth → Layout → Workspace/Project navigation → Board view → Task detail modal → Notifications → Dashboard.

---

## 19. Deployment

### 19.1 Local
- SQL Server LocalDB or Docker container.
- API: `dotnet run` on port 5001.
- Angular: `ng serve` on 4200.
- SignalR: same port as API.
- Hangfire dashboard: `/hangfire` (dev open, prod auth-protected).

### 19.2 Production (Azure)
- Azure App Service (Linux, B1+) for API.
- Azure Static Web Apps for frontend.
- Azure SQL Database (Basic tier).
- Azure Blob Storage for attachments.
- Application Insights for telemetry.
- Azure Key Vault for secrets.

### 19.3 CI/CD
- GitHub Actions: build + test on PR; deploy on merge to main.

---

## 20. Definition of Done (per feature)

- [ ] Service method implemented.
- [ ] FluentValidation rules on all input DTOs.
- [ ] Controller endpoint with auth + role attributes.
- [ ] AutoMapper profile.
- [ ] Unit tests (happy + 2 failures min).
- [ ] Integration test of endpoint.
- [ ] Tenant isolation test (if tenant-scoped).
- [ ] SignalR broadcast (if real-time relevant).
- [ ] ActivityLog write (if mutation).
- [ ] Swagger doc.
- [ ] XML comments in Turkish.
- [ ] No build warnings.

---

## 21. Open Questions / Future Decisions

Items NOT decided here. AI must ask before implementing:

1. Username field separate from email? (MVP: no, use email; mentions use email-prefix.)
2. Public board sharing (read-only link)? (V2 feature, not MVP.)
3. Time entry billable rate / invoicing? (V2.)
4. Custom task statuses beyond list-based? (V2; MVP uses list as status.)
5. Soft delete cascade: when project deleted, what about its boards and tasks? (MVP: cascade soft-delete all descendants; prevent if project has open active tasks → error, force user to confirm.)
6. Avatar upload? (MVP: gravatar by email hash.)

---

## 22. Companion Documents
- **`ENTITIES.md`**: Full entity definitions.
- **`API_CONTRACTS.md`**: Every endpoint with DTOs and validation.
- **`AI_INSTRUCTIONS.md`**: How the AI assistant should behave during implementation.

---

## 23. Instructions to the AI Implementer

Same as Randevulu's spec:
1. Read all spec files first.
2. Follow Implementation Order in Section 15 strictly.
3. Ask before implementing open questions (Section 21).
4. Write tests as you go.
5. Vertical slice: complete one feature end-to-end before moving on.
6. Show planned file list before generating large code blocks.
7. After each phase, propose a self-review checklist.
8. Never introduce dependencies not in Section 2.3.
9. Stick to coding standards in Section 16.
10. Code in English; explanations + XML docs in Turkish.
