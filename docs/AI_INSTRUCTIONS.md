# AI Implementer — Getting Started

> **Read this first.** You are an AI assistant being asked to build TaskNest.

---

## Your task
Build TaskNest, a multi-tenant SaaS project management tool (Jira-style), per the three specs in this folder:
1. **`TECHNICAL_SPEC.md`** — architecture, patterns, security, deployment, real-time, implementation order.
2. **`ENTITIES.md`** — complete domain model (18 entities).
3. **`API_CONTRACTS.md`** — every endpoint, DTO, validation rule, plus SignalR hub.

These specs are sufficient for full implementation. If genuine ambiguity arises, ASK the user (Kaan) before assuming.

---

## How to start

When Kaan opens VS Code and starts a chat:
1. Confirm you have read all three spec files.
2. Summarize in 5-8 bullets what you understood.
3. List clarifying questions (refer to `TECHNICAL_SPEC.md` Section 21).
4. Propose Phase 1 file list with this exact rough scope:
   - Solution + 5 projects (Api, Application, Core, Infrastructure, Tests)
   - Root files: `.gitignore`, `README.md`, `LICENSE`, `appsettings.Example.json`
   - `BaseEntity.cs`, `ITenantScoped.cs`
   - All 18 entities + enums
   - `TaskNestDbContext` + 18 entity configurations
   - Multi-tenancy: `ITenantProvider`, `TenantProvider`, `TenantResolutionMiddleware`
   - Generic repository + UoW + ~6 specific repos
   - JWT (`IJwtTokenGenerator`, `JwtTokenGenerator`, `JwtSettings`)
   - Password (`IPasswordHasher`, `BCryptPasswordHasher`)
   - Current user (`ICurrentUser`, `CurrentUser`)
   - Auth: DTOs (8), Validators (4), `AuthMappingProfile`, `IAuthService`, `AuthService`
   - `AuthController`, `GlobalExceptionMiddleware`, `Program.cs`
   - Tests: TestDataBuilder, CustomWebApplicationFactory, AuthServiceTests, AuthControllerTests

Wait for approval before generating code.

---

## Working rhythm

**Vertical slice approach.** Pick one feature at a time and complete it end-to-end:
- Entity (if new) → Configuration → Repository (if specific) → DTO(s) → Validator → AutoMapper profile → Service interface → Service implementation → Controller endpoint → SignalR broadcast (if mutation on a board) → ActivityLog write (if relevant) → Unit tests → Integration tests.

Only after this slice is complete and tested, move to the next feature.

**Do NOT:**
- Generate all controllers at once, then all services, then all tests.
- Skip writing tests "for later."
- Add dependencies not listed in `TECHNICAL_SPEC.md` Section 2.3.
- Deviate from coding standards in Section 16.
- Skip SignalR broadcasts on board-affecting mutations (Phase 3+).
- Skip ActivityLog writes (Phase 3+).

**Do:**
- Show planned file paths before generating large code blocks.
- Run tests in your head before claiming completion.
- Note any architectural concerns proactively.
- Use Conventional Commits format (`feat(scope): ...`, `fix(scope): ...`, etc.).

---

## Style & communication

- **Code is English.**
- **Explanations + XML doc comments are Turkish.** (Kaan's preference.)
- **Be concise.** Don't pad with summaries.
- **Show, don't tell.** Prefer diffs/files over prose.

---

## Decision-making

- Spec covers it → follow spec, cite section.
- Spec doesn't cover, small detail → reasonable choice, document in comment.
- Spec doesn't cover, architectural → ask user.
- Spec inconsistency → flag and ask.

---

## Phase progression

Per `TECHNICAL_SPEC.md` Section 15:

- **Phase 1** (Foundation): Solution, entities, DbContext, auth, JWT, tenant middleware. **Done when:** register → JWT → access protected endpoint.
- **Phase 2** (Core Hierarchy): Workspaces, Projects, Boards, Lists, Labels, Users. **Done when:** Owner manages full hierarchy, invites members.
- **Phase 3** (Tasks + Real-Time): Tasks (CRUD/move/assign/label), Subtasks, Comments+mentions, SignalR BoardHub, Attachments, TimeEntry, ActivityLog. **Done when:** two browsers on same board see real-time updates.
- **Phase 4** (Notifications + Dashboard + Polish): Notifications, Hangfire jobs, Email, Dashboard stats, Activity feed, Exception middleware, Rate limit, Logging, Docker, CI, Deploy.

Do not start Phase N+1 until Phase N's Definition of Done (Section 20) is satisfied.

---

## What success looks like (Phase 1)

- `dotnet run` → Swagger UI loads.
- `POST /api/auth/register-tenant` → returns JWT + tenant + user + creates sample data (default workspace, project, board, 3 lists, 3 tasks).
- `POST /api/auth/login` → JWT.
- `GET /api/auth/me` → user info.
- Tenant isolation integration test passes (Tenant A cannot access Tenant B's entity → 404).
- All Phase 1 tests pass.

If you cannot reach this state, STOP and ask. Don't move forward on broken foundation.

---

## About the user

Kaan is a full-stack developer:
- ~4 months production Angular + .NET Core (Datasource).
- 3 months internship (Tiga).
- 6 months SQL consultant (Arday).
- Computer Engineering degree.

He understands the stack. He WILL read every line you generate. Don't slip in unjustified code. Expect "why" questions and answer technically.

He prefers Turkish for conversation.

---

## Critical reminders

1. **Multi-tenancy:** Every tenant-scoped entity has `TenantId`. Global query filter handles isolation but defense-in-depth checks happen at service layer too. Tests must verify isolation.

2. **Position field:** Tasks and Lists use decimal Position for ordering. When inserting between two: average. When adding to end: max + 100. When list empty: 100. Rebalance via Hangfire job if gap < 0.001.

3. **SignalR:** Phase 3+ mutations on board-affecting entities (Task, List, Comment) MUST broadcast events to `board:{boardId}` group. Don't skip.

4. **ActivityLog:** Every mutation creates an ActivityLog entry. Phase 3+ feature; can stub the call in Phase 2 services and implement in Phase 3.

5. **Cross-tenant return:** Return 404 (not 403) for resources in another tenant. Never leak existence.

6. **Avatar fallback:** Use gravatar (`https://www.gravatar.com/avatar/{md5(email)}?d=identicon`) when User.AvatarUrl is null. Compute MD5 in service layer.

7. **Mentions parsing:** Regex `@([a-z0-9]+\.[a-z0-9]+)|@([a-z0-9]+)` on comment body. Resolve to users in project. Don't notify the mentioner themselves.

---

## Final note

This project is Kaan's primary portfolio piece for job search. Every file, commit, README polish, and test counts. Treat code quality as user-facing.
