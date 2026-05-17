# TaskNest Manuel Test Plan

## Phase 2 Smoke Test (5 dakika)

### Senaryo 1: Tenant Registration
1. POST /api/auth/register-tenant → 201 + JWT
2. Sample data oluştu mu? (workspace, project, board, 3 list, 3 task)

### Senaryo 2: Workspace + Project + Authorization
3. POST /api/workspaces → 201 (Owner JWT ile)
4. POST /api/projects → 201
5. GET /api/projects?workspaceId=... → 200, myRole=Admin

### Senaryo 3: Invitation Flow + Role-Based Auth
6. POST /api/users/invite (Member rolü ile) → 201 + rawToken
7. Logout (Authorize → Logout)
8. GET /api/auth/invitation/{rawToken} → 200
9. POST /api/auth/accept-invitation → 200 + yeni JWT
10. GET /api/users (yeni JWT) → 200, 2 user listesi
11. POST /api/users/invite (Member JWT) → 403 ✅ (KRİTİK SECURITY TEST)

### Senaryo 4: Validation Pipeline
12. POST /api/projects with color="kırmızı" → 400 BadRequest ✅