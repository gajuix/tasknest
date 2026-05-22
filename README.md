<div align="center">

# 🪺 TaskNest

### *Real-time multi-tenant project management for small teams*

**"Build less. Ship faster. Never lose a task."**

[![CI](https://github.com/emirkaanyapici/tasknest/actions/workflows/ci.yml/badge.svg)](https://github.com/emirkaanyapici/tasknest/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular_18-DD0031?style=for-the-badge&logo=angular&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge&logo=microsoft-sql-server&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-0A66C2?style=for-the-badge&logo=microsoft&logoColor=white)
![Azure](https://img.shields.io/badge/Azure_Blob-0089D6?style=for-the-badge&logo=microsoft-azure&logoColor=white)
![License](https://img.shields.io/badge/license-MIT-green?style=for-the-badge)

</div>

---

## What is TaskNest?

TaskNest is a **production-grade Jira/Asana-style project management API** built from scratch with Clean Architecture in .NET 8. It demonstrates multi-tenant SaaS architecture, real-time collaboration via SignalR, role-based access control, file storage, time tracking, and a full audit trail — all with 216 passing tests and zero build warnings.

> 📸 **Screenshot / Demo** — *Frontend in progress (Phase 4). API is fully operational — hit `/swagger` after running locally.*

---

## ✨ Feature Highlights

| Category | Features |
|----------|----------|
| 🔐 **Auth & Security** | JWT access tokens (1h) + refresh token rotation (14d), BCrypt passwords (work factor 11), SHA-256 hashed tokens |
| 🏢 **Multi-tenancy** | Shared-DB / shared-schema with EF Core global query filters — cross-tenant access always returns 404 |
| ⚡ **Real-time** | SignalR `BoardHub` — live task moves, comments, list updates broadcast to all board members |
| 🗂️ **Hierarchy** | Tenant → Workspace → Project → Board → List → Task → Subtask (7 levels) |
| 👥 **RBAC** | 3-level roles: Tenant (Owner/Admin/Member) × Workspace × Project — fine-grained permission checks |
| 🃏 **Kanban** | Decimal-position ordering algorithm, drag-and-drop safe, auto-rebalance on gap collapse |
| 💬 **Comments** | Threaded comments, `@mention` parsing with Turkish diacritics normalization, auto-notifications |
| 📎 **Attachments** | Azure Blob Storage upload/download, SAS URL generation, MIME-type allow-list |
| ⏱️ **Time Tracking** | Start/stop timer per task, auto-stop running timer on new start, duration calculation |
| 🔔 **Notifications** | In-app notifications (mention, assignment), unread count badge, mark-all-read |
| 📋 **Activity Log** | Transactional audit trail — every mutation writes a log in the same `SaveChanges` call |
| 🧪 **Testing** | 216 tests — unit (Moq + FluentAssertions) + integration (WebApplicationFactory + InMemory DB) |

---

## 🏛️ Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Client (Angular / curl)               │
└──────────────────────────┬──────────────────────────────────┘
                           │ HTTP / WebSocket
┌──────────────────────────▼──────────────────────────────────┐
│  TaskNest.Api  (ASP.NET Core 8)                             │
│  ┌─────────────┐  ┌──────────┐  ┌──────────────────────┐   │
│  │ Controllers │  │ BoardHub │  │ Filters / Middleware  │   │
│  │ (REST)      │  │(SignalR) │  │ GlobalException       │   │
│  └──────┬──────┘  └────┬─────┘  │ TenantResolution      │   │
│         │              │        │ ValidationActionFilter│   │
└─────────┼──────────────┼────────┴──────────────────────┘   │
          │ depends on   │                                     
┌─────────▼──────────────▼─────────────────────────────────┐  
│  TaskNest.Application  (Business Logic)                   │  
│  Services · DTOs · Validators · Mappings · IActivityLogger│  
└─────────────────────────┬─────────────────────────────────┘  
          implements      │ depends on                         
┌─────────────────────────▼──────┐  ┌──────────────────────┐  
│  TaskNest.Core  (Domain)       │  │  TaskNest.             │  
│  Entities · Interfaces ·       │  │  Infrastructure       │  
│  Enums · Exceptions            │  │  EF Core · Repos ·    │  
│  (zero dependencies)           │  │  Azure Blob · JWT     │  
└────────────────────────────────┘  └──────────────────────┘  
```

**Key architectural decisions:**

- **Clean Architecture** — Core has zero external dependencies; all boundaries flow inward
- **IUnitOfWork pattern** — single `SaveChangesAsync` commits business data + activity log atomically
- **Global query filters** — `!IsDeleted && TenantId == currentTenant` applied at the EF Core level; no per-query filtering needed
- **Soft delete + HardRemove** — `SaveChangesAsync` override intercepts `Deleted` state; `HardDeleteIds` set allows true deletes when needed
- **Defense in depth** — tenant isolation enforced at: (1) JWT middleware, (2) service authorization checks, (3) EF global filters

### Multi-tenancy Strategy

```
One SQL Server database
One schema (no per-tenant schemas)
TenantId column on every tenant-scoped table
EF Core HasQueryFilter: !IsDeleted && TenantId == provider.TenantId
Cross-tenant access → 404 (never 403 — prevents entity existence disclosure)
```

---

## 🛠️ Tech Stack

| Layer | Technology |
|-------|-----------|
| **Runtime** | .NET 8 / ASP.NET Core 8 |
| **ORM** | Entity Framework Core 8 (Code-First, SQL Server) |
| **Real-time** | ASP.NET Core SignalR (typed hub `IBoardHubClient`) |
| **Authentication** | JWT Bearer + Refresh Token rotation |
| **Validation** | FluentValidation 11 (auto-wired via `ValidationActionFilter`) |
| **Mapping** | AutoMapper 12 (`ConstructUsing` pattern for positional records) |
| **Logging** | Serilog (Console + File sinks) |
| **Storage** | Azure Blob Storage / Azurite (dev) |
| **Background** | Hangfire (ready, Phase 4) |
| **Password** | BCrypt.Net-Next (work factor 11) |
| **Testing** | xUnit + Moq + FluentAssertions + WebApplicationFactory |
| **Frontend** | Angular 18 + TypeScript (Phase 4 — in progress) |

---

## 📊 Project Stats

| Metric | Value |
|--------|-------|
| 📁 Source files | 280+ `.cs` files |
| 📝 Lines of code | 14,000+ lines |
| ✅ Tests passing | **216 / 216** |
| 🌐 API endpoints | 65+ REST endpoints |
| 🔌 Domain entities | 19 entity classes |
| 🏗️ Layers | 4 (Core / Application / Infrastructure / Api) |
| 🧪 Test types | Unit (Moq) + Integration (WebApplicationFactory) |
| ⚡ Migrations | 1 (full schema, 19 tables) |

---

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server) (or SQL Server Express / LocalDB)
- [Azure Storage Emulator / Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) *(optional — only needed for file uploads)*

### Setup

```bash
# 1. Clone the repository
git clone https://github.com/emirkaanyapici/tasknest.git
cd tasknest

# 2. Configure secrets (never commit these)
cd src/TaskNest.Api

dotnet user-secrets set "Jwt:SecretKey" "your-super-secret-key-minimum-32-characters"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Server=.;Database=TaskNest;Trusted_Connection=True;TrustServerCertificate=True;"

# For Azure Blob (or Azurite):
dotnet user-secrets set "AzureStorage:ConnectionString" "UseDevelopmentStorage=true"
dotnet user-secrets set "AzureStorage:ContainerName" "attachments"
```

### Database Migration

```bash
# From repository root
dotnet ef migrations add InitialCreate \
  --project src/TaskNest.Infrastructure \
  --startup-project src/TaskNest.Api

dotnet ef database update \
  --project src/TaskNest.Infrastructure \
  --startup-project src/TaskNest.Api
```

### Run

```bash
dotnet run --project src/TaskNest.Api
# API: https://localhost:7001
# Swagger: https://localhost:7001/swagger
```

### Run Tests

```bash
dotnet test
# Expected: 216/216 passed, 0 failed, 0 skipped
```

---

## 📖 API Documentation

### Swagger UI
Navigate to `https://localhost:7001/swagger` after running locally. All endpoints are documented with request/response schemas.

### Authentication Flow

```
POST /api/auth/register-tenant   → Create tenant + first Owner account
POST /api/auth/login             → Get access token (1h) + refresh token (14d)
POST /api/auth/refresh           → Rotate refresh token (SHA-256 hashed in DB)
POST /api/auth/logout            → Revoke refresh token
```

### SignalR — BoardHub

```javascript
// Connect
const connection = new HubConnectionBuilder()
  .withUrl("/hubs/board", { accessTokenFactory: () => jwtToken })
  .build();

// Join a board room (triggers access check + tenant resolution)
await connection.invoke("JoinBoard", boardId);

// Listen for live events
connection.on("TaskUpdated", (task) => { /* update UI */ });
connection.on("TaskMoved",   (event) => { /* reorder kanban */ });
connection.on("CommentAdded",(comment) => { /* append comment */ });
```

### Key Endpoint Groups

| Group | Base Path | Notes |
|-------|-----------|-------|
| Auth | `/api/auth` | Register, login, refresh, invitation flow |
| Workspaces | `/api/workspaces` | CRUD + member management |
| Projects | `/api/projects` | CRUD + member RBAC |
| Boards | `/api/boards` | Kanban boards with full nested data |
| Lists | `/api/lists` | Columns within boards |
| Tasks | `/api/tasks` | Full task lifecycle (create/update/move/assign/complete) |
| Comments | `/api/comments` | Threaded with `@mention` parsing |
| Attachments | `/api/attachments` | Multipart upload → Azure Blob |
| Time Entries | `/api/time-entries` | Start/stop timer per task |
| Notifications | `/api/notifications` | Paged list, mark-read, unread count |
| Activity | `/api/activity` | Audit log by project or user |
| Users | `/api/users` | Profile management, invitation system |

---

## 🔒 Security Highlights

```
┌─────────────────────────────────────────────────────────────┐
│                  Defense-in-Depth Model                      │
│                                                             │
│  Layer 1 — TenantResolutionMiddleware                       │
│    JWT → extract tenant_id claim → set TenantProvider       │
│                                                             │
│  Layer 2 — WorkspaceAuthorizationService                    │
│    EnsureCanAccessProjectAsync() per business operation     │
│                                                             │
│  Layer 3 — EF Core Global Query Filters                     │
│    TenantId == provider.TenantId on every DB query          │
│                                                             │
│  Result: cross-tenant access returns 404, never 403.        │
│  Entity existence is never disclosed to other tenants.      │
└─────────────────────────────────────────────────────────────┘
```

- **JWT** — `MapInboundClaims = false` + `DefaultInboundClaimTypeMap.Clear()` prevent .NET's automatic claim remapping
- **Refresh tokens** — stored as SHA-256 hash in DB; plain token only in HTTP response, never persisted
- **Passwords** — BCrypt with work factor 11 (~300ms hashing — brute-force resistant)
- **File uploads** — MIME-type + extension allow-list, max 25 MB enforced before upload
- **RBAC** — Owner > Admin > Member across 3 scopes; invite-only workspace/project membership

---

## 🗺️ Roadmap

- ✅ **Phase 1** — Auth, JWT, multi-tenant foundation, BCrypt, refresh tokens
- ✅ **Phase 2** — Workspaces, Projects, Boards, Lists, Labels, RBAC, invitation flow
- ✅ **Phase 3** — Tasks (full lifecycle), SignalR real-time, Subtasks, Comments, Attachments, Time tracking, Activity log, Notifications
- ✅ **Phase 4** — Backend production polish: Docker, CI/CD, Hangfire jobs, rate limiting, health checks
- ✅ **Phase 5** — Angular 20 frontend: kanban board, drag-drop, real-time SignalR, member management, full task workflow
- 📅 **Phase 6** — Email notifications, OAuth2 (Google/GitHub), mobile app (.NET MAUI)

---

---

## 🖥️ Frontend (Angular 20)

```bash
cd tasknest-web
npm install
ng serve        # http://localhost:4200
```

**Production build:**
```bash
ng build --configuration=production
# Output: dist/tasknest-web/browser
```

| | |
|---|---|
| **Framework** | Angular 20, standalone components everywhere |
| **State** | `BehaviorSubject` + `signal()` — no NgRx |
| **Real-time** | SignalR `BoardHub` with auto-reconnect |
| **Drag-drop** | Angular CDK with optimistic updates + rollback |
| **Forms** | Reactive Forms, `ngModel` for inline editing |
| **Change Detection** | `OnPush` throughout |

**Key features implemented:**
- Kanban board with cross-column drag-drop
- Real-time task moves via SignalR (idempotent mutations prevent double-apply)
- Task detail dialog: inline editing, subtasks, comments, `@mention`, attachments, time tracker
- Workspace + Project member management (workspace-first constraint enforced in UI)
- Notification bell with 60s polling
- My Tasks page with status/priority filters
- Settings page (profile update)
- Invite member flow with copyable token link

---

## 👤 Author

**Emir Kaan Yapıcı**

Software developer building full-stack .NET + Angular applications with a focus on clean architecture and production-quality code.

[![LinkedIn](https://img.shields.io/badge/LinkedIn-0A66C2?style=flat&logo=linkedin&logoColor=white)](https://www.linkedin.com/in/emirkaanyapici)
[![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat&logo=github&logoColor=white)](https://github.com/emirkaanyapici)

---

## 📄 License

This project is licensed under the **MIT License** — see [LICENSE](LICENSE) for details.

---

<div align="center">

*If this codebase impressed you, feel free to reach out — I'm open to interesting opportunities.*

⭐ Star this repo if you found it useful!

</div>
