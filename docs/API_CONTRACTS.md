# TaskNest — API Contracts

> Complete API surface. Every endpoint, every DTO, every validation rule.
> Base URL: `/api`
> All authenticated endpoints require `Authorization: Bearer {accessToken}`.

---

## Common Conventions

### Pagination
```json
{ "items": [...], "totalCount": 142, "page": 1, "pageSize": 20, "totalPages": 8 }
```
Query params: `?page=1&pageSize=20&sortBy=...&sortDir=asc|desc&search=...`

### Error response
```json
{
  "errorCode": "TASK_NOT_FOUND",
  "message": "Görev bulunamadı.",
  "errors": null,
  "traceId": "00-abc..."
}
```

### Cross-tenant access → 404 (never 403).

### Standard status codes
200 OK · 201 Created · 204 No Content · 400 Validation · 401 Unauthorized · 403 Forbidden · 404 Not Found · 409 Conflict · 422 Business Rule · 429 Rate Limit · 500 Server Error

---

## 1. AuthController — `/api/auth`

### 1.1 `POST /register-tenant` (anonymous)

**Request:**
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

**Validation:**
- `companyName`: required, 2-200, trimmed.
- `slug`: required, 3-50, regex `^[a-z0-9]+(?:-[a-z0-9]+)*$`, unique.
- `ownerEmail`: required, email format, max 200, globally unique.
- `ownerPassword`: required, 8-100, must have 1 upper + 1 lower + 1 digit.
- `ownerFirstName`, `ownerLastName`: required, 2-100.

**Side effects (in single transaction):**
- Create Tenant, User (Owner role), default Workspace, default Project, default Board with 3 lists (To Do / In Progress / Done), 3 sample tasks.

**Response (201):**
```json
{
  "tenant": { "id":"...","companyName":"Acme Inc","slug":"acme","plan":"Free" },
  "user": { "id":"...","email":"...","firstName":"Ada","lastName":"Lovelace","tenantRole":"Owner" },
  "accessToken": "eyJ...",
  "refreshToken": "..."
}
```

**Errors:** 400 VALIDATION_ERROR · 409 DUPLICATE_SLUG · 409 DUPLICATE_EMAIL

---

### 1.2 `POST /login` (anonymous)

**Request:** `{ "email":"...", "password":"..." }`

**Response (200):**
```json
{
  "user": {
    "id":"...","email":"...","firstName":"...","lastName":"...",
    "tenantRole":"Owner","tenantId":"...","tenantSlug":"acme","tenantCompanyName":"Acme Inc",
    "avatarUrl":null
  },
  "accessToken":"...","refreshToken":"..."
}
```

**Errors:** 401 INVALID_CREDENTIALS · 403 ACCOUNT_INACTIVE

**Side effects:** Updates `User.LastLoginAt`.

---

### 1.3 `POST /refresh` (anonymous)
Request: `{ "refreshToken": "..." }` → Same shape as login. Rotates token. 401 INVALID_REFRESH_TOKEN if fail.

### 1.4 `POST /logout` (auth)
Revokes all refresh tokens for current user. 204.

### 1.5 `GET /me` (auth)
Returns current user DTO (same as login `user` field).

### 1.6 `GET /invitation/{token}` (anonymous)
**Response (200):**
```json
{ "email":"...","firstName":"...","lastName":"...","tenantRole":"Member","tenantCompanyName":"Acme","expiresAt":"..." }
```
**Errors:** 404 INVITATION_NOT_FOUND · 410 INVITATION_EXPIRED · 410 INVITATION_USED

### 1.7 `POST /accept-invitation` (anonymous)
Request: `{ "token":"...", "password":"..." }` → Auto-login response shape.

---

## 2. TenantController — `/api/tenants/me`

### 2.1 `GET /` (auth)
```json
{ "id":"...","companyName":"...","slug":"acme","plan":"Free","timeZone":"Europe/Istanbul","trialEndsAt":null }
```

### 2.2 `PUT /` (auth, Owner only)
Request: `{ "companyName":"...","timeZone":"..." }`
Validation: companyName 2-200; timeZone valid IANA ID.

---

## 3. UserController — `/api/users`

### 3.1 `GET /` (auth)
Query: `?page=1&pageSize=20&search=&tenantRole=&isActive=true`
List of users in current tenant.

### 3.2 `GET /{id}` (auth)
User DTO. 404 if not in tenant.

### 3.3 `POST /invite` (auth, Owner/Admin)
Request: `{ "email":"...","firstName":"...","lastName":"...","tenantRole":"Member" }`
Validation: email required+format; firstName/lastName 2-100; tenantRole one of Admin/Member.

**Response (201):** `{ "invitationId":"...","email":"...","expiresAt":"..." }`

**Errors:** 409 USER_ALREADY_EXISTS · 409 ACTIVE_INVITATION_EXISTS

### 3.4 `POST /invitations/{id}/resend` (auth, Owner/Admin)
Revokes old + creates new + resends email.

### 3.5 `DELETE /invitations/{id}` (auth, Owner/Admin)
Cancels pending invitation. 204.

### 3.6 `PUT /{id}` (auth, Owner only)
Update name, role, isActive. Cannot demote last Owner.
**Errors:** 422 CANNOT_DEMOTE_LAST_OWNER · 422 CANNOT_DEACTIVATE_LAST_OWNER

### 3.7 `DELETE /{id}` (auth, Owner only)
Soft-delete user. Prevented if they own any project as sole admin (must reassign first).
**Errors:** 422 USER_HAS_SOLE_OWNERSHIPS · 422 CANNOT_DELETE_LAST_OWNER

---

## 4. WorkspaceController — `/api/workspaces`

### 4.1 `GET /` (auth)
Returns workspaces the user can see (own memberships + all if Owner/Admin).
```json
[ { "id":"...","name":"Engineering","color":"#7C3AED","memberCount":5,"projectCount":3,"myRole":"Admin" } ]
```

### 4.2 `GET /{id}` (auth, member or tenant admin)
Workspace detail including members list.

### 4.3 `POST /` (auth, Owner/Admin)
Request: `{ "name":"...","description":"...","color":"#7C3AED" }`
Validation: name 2-100; description 0-1000; color hex.
Creator auto-added as workspace Admin.

### 4.4 `PUT /{id}` (auth, workspace Admin or tenant Owner)
Same shape; updates name, description, color.

### 4.5 `DELETE /{id}` (auth, workspace Admin or tenant Owner)
Cascade soft-deletes projects, boards, lists, tasks.
**Errors:** 422 WORKSPACE_HAS_ACTIVE_PROJECTS (requires force=true query param to confirm).

### 4.6 `POST /{id}/members` (auth, workspace Admin or tenant Owner)
Request: `{ "userId":"...","role":"Member" }`
Validation: userId in tenant; role one of Admin/Member/Viewer.
**Errors:** 409 ALREADY_MEMBER

### 4.7 `PATCH /{id}/members/{userId}` (auth, workspace Admin)
Request: `{ "role":"Admin" }`

### 4.8 `DELETE /{id}/members/{userId}` (auth, workspace Admin)
Removes membership. Cannot remove last Admin.
**Errors:** 422 CANNOT_REMOVE_LAST_ADMIN

---

## 5. ProjectController — `/api/projects`

### 5.1 `GET /` (auth)
Query: `?workspaceId=...&status=Active`
Returns projects visible to user.
```json
[ { "id":"...","name":"...","color":"...","icon":"🚀","status":"Active","workspaceId":"...","workspaceName":"...","taskCount":24,"completedTaskCount":12,"myRole":"Admin" } ]
```

### 5.2 `GET /{id}` (auth, member or workspace/tenant admin)
Project detail incl. members, label list summary.

### 5.3 `POST /` (auth, workspace Admin/Member, or tenant Owner/Admin)
Request: `{ "workspaceId":"...","name":"...","description":"...","color":"...","icon":"🚀","startDate":null,"endDate":null }`
Validation: name 2-100; description 0-2000; workspaceId must be a workspace user is member of (or tenant admin); endDate ≥ startDate if both present.
Creator auto-added as project Admin.

### 5.4 `PUT /{id}` (auth, project Admin or workspace Admin)
Same shape, plus `status` (Active|OnHold|Completed|Archived).

### 5.5 `DELETE /{id}` (auth, project Admin)
Cascade soft-delete boards/lists/tasks.

### 5.6 `POST /{id}/members` (auth, project Admin)
`{ "userId":"...","role":"Member" }`

### 5.7 `PATCH /{id}/members/{userId}` (auth, project Admin)
Change role. Cannot demote last Admin.

### 5.8 `DELETE /{id}/members/{userId}` (auth, project Admin)
Remove member. Reassign their open tasks first (returns conflict if they have open tasks).
**Errors:** 422 USER_HAS_OPEN_TASKS (provide list in error detail).

---

## 6. BoardController — `/api/boards`

### 6.1 `GET /by-project/{projectId}` (auth, project member)
List of boards in project, ordered by Position.

### 6.2 `GET /{id}/full` (auth, project member)
**Returns full board state for kanban rendering:**
```json
{
  "id":"...","name":"Sprint 3","description":"...","projectId":"...","projectName":"...",
  "lists":[
    {
      "id":"...","name":"To Do","color":"...","position":100.0,"wipLimit":null,
      "tasks":[
        {
          "id":"...","title":"...","priority":"Normal","dueDate":null,"isCompleted":false,
          "position":100.0,"assigneeUserId":"...","assigneeName":"Ada L.","assigneeAvatarUrl":null,
          "subtaskCount":3,"subtaskCompletedCount":1,"commentCount":2,"attachmentCount":0,
          "labels":[{"id":"...","name":"bug","color":"#EF4444"}]
        }
      ]
    }
  ]
}
```

### 6.3 `POST /` (auth, project Admin/Member)
Request: `{ "projectId":"...","name":"...","description":"..." }`
Position computed as last + 100.
**Side effects:** create board + 3 default lists (To Do/In Progress/Done) for convenience.

### 6.4 `PUT /{id}` (auth, project Admin/Member)
Update name/description.

### 6.5 `DELETE /{id}` (auth, project Admin)
Soft-delete cascade.

### 6.6 `PATCH /{id}/position` (auth, project Admin/Member)
Request: `{ "afterBoardId":"..." }` or `{ "position":150.0 }` — reorder within project.

---

## 7. ListController — `/api/lists`

### 7.1 `POST /` (auth, project member)
Request: `{ "boardId":"...","name":"...","color":"#94A3B8","wipLimit":null }`
Position = max + 100.

### 7.2 `PUT /{id}` (auth, project member)
Update name, color, wipLimit.

### 7.3 `DELETE /{id}` (auth, project Admin)
Cascade soft-delete tasks.
**Errors:** 422 LIST_HAS_OPEN_TASKS unless `?force=true`.

### 7.4 `PATCH /{id}/position` (auth, project member)
Request: `{ "afterListId":"..." }` to move list left/right.
**Broadcasts:** `ListsReordered` event.

### 7.5 `POST /reorder` (auth, project member)
Bulk reorder. Request: `{ "boardId":"...","orderedListIds":["...","...","..."] }`
Server recomputes all positions to 100, 200, 300...
**Broadcasts:** `ListsReordered`.

---

## 8. TaskController — `/api/tasks`

### 8.1 `POST /` (auth, project member)
Request:
```json
{
  "listId":"...",
  "title":"...",
  "description":"...",
  "priority":"Normal",
  "dueDate":"2026-06-01T17:00:00Z",
  "assigneeUserId":null,
  "labelIds":[],
  "estimatedMinutes":0
}
```
Validation: title 1-300; description max nvarchar(max); priority enum; dueDate UTC; labelIds must all belong to same project as list's board.

**Side effects:** ActivityLog "Created"; SignalR `TaskCreated` to `board:{boardId}`.

### 8.2 `GET /{id}` (auth, project member)
Full task DTO with all relations (subtasks, comments, attachments, labels, time entries summary).

### 8.3 `PUT /{id}` (auth, project member)
Update title, description, priority, dueDate, estimatedMinutes.
**Side effects:** SignalR `TaskUpdated`.

### 8.4 `PATCH /{id}/move` (auth, project member)
```json
{
  "targetListId":"...",          // may be same as current
  "afterTaskId":"...",           // null = put at top
  "beforeTaskId":"..."           // alternative; one of these must be provided OR both null for empty list
}
```
Server computes new position by averaging neighbors.
Validation: targetListId must belong to same board as task's current list.
**Side effects:** ActivityLog "Moved"; SignalR `TaskMoved`.

### 8.5 `PATCH /{id}/assign` (auth, project member)
Request: `{ "assigneeUserId":"..." }` (null to unassign)
**Side effects:** Notification (Assigned/Unassigned); ActivityLog; SignalR `TaskUpdated`.

### 8.6 `PATCH /{id}/complete` (auth, project member)
Request: `{ "isCompleted":true }`
**Side effects:** ActivityLog Completed/Reopened; SignalR `TaskUpdated`.

### 8.7 `PATCH /{id}/labels` (auth, project member)
Request: `{ "labelIds":["...","..."] }` (full replace)
**Side effects:** ActivityLog LabelAdded/Removed; SignalR `TaskUpdated`.

### 8.8 `DELETE /{id}` (auth, project Admin)
Soft-delete + cascade soft-delete subtasks/comments/attachments/time entries.
**Side effects:** ActivityLog; SignalR `TaskDeleted`.

### 8.9 `GET /my-tasks` (auth)
Query: `?status=open|completed|all&page=1&pageSize=20`
Tasks assigned to current user across all their projects.

### 8.10 `GET /search` (auth)
Query: `?q=keyword&projectId=&assigneeUserId=&priority=&labelId=&dueBefore=&dueAfter=`
Full-text-ish search via LIKE on title/description.

---

## 9. SubtaskController — `/api/subtasks`

### 9.1 `POST /` (auth)
Request: `{ "taskItemId":"...","title":"..." }`
Position = max + 100 within parent task.

### 9.2 `PUT /{id}` (auth)
Update title.

### 9.3 `PATCH /{id}/complete` (auth)
`{ "isCompleted":true }`

### 9.4 `DELETE /{id}` (auth)

### 9.5 `PATCH /{id}/position` (auth)
Reorder within parent task. `{ "afterSubtaskId":"..." }`

---

## 10. CommentController — `/api/comments`

### 10.1 `POST /` (auth)
Request: `{ "taskItemId":"...","body":"@ada.lovelace this is urgent!","replyToCommentId":null }`
Validation: body 1-10000.
**Side effects:**
- Parse `@username` mentions; create Notifications for mentioned users in project.
- ActivityLog CommentAdded.
- SignalR `CommentAdded` to board.

### 10.2 `GET /by-task/{taskId}` (auth)
Paginated comments ordered by CreatedAt ASC.

### 10.3 `PUT /{id}` (auth, author only)
Update body; sets IsEdited=true.

### 10.4 `DELETE /{id}` (auth, author or project Admin)
Soft-delete; ActivityLog CommentDeleted.

---

## 11. AttachmentController — `/api/attachments`

### 11.1 `POST /` (auth, multipart/form-data)
Form: `taskItemId` + `file`.
Validation: file size ≤ 25MB; content-type allowed.
**Side effects:** Upload to Azure Blob `{tenantId}/{taskId}/{guid}-{filename}`; persist Attachment row.
**Response (201):** Attachment DTO with `downloadUrl` (SAS, 1h expiry).

### 11.2 `GET /{id}/download-url` (auth, project member)
Regenerate SAS URL (1h expiry). Response: `{ "url":"...","expiresAt":"..." }`

### 11.3 `DELETE /{id}` (auth, uploader or project Admin)
Soft-delete metadata. Blob retained 30 days for recovery; periodic Hangfire job purges.

---

## 12. TimeEntryController — `/api/time-entries`

### 12.1 `POST /start` (auth)
Request: `{ "taskItemId":"...","note":null }`
**Side effects:** Auto-stops user's currently running entry; creates new entry with StartedAt=now.
**Response (201):** TimeEntry DTO with computed total task time so far.

### 12.2 `POST /{id}/stop` (auth, owner)
Sets EndedAt=now; computes DurationSeconds.
**Errors:** 422 ENTRY_ALREADY_STOPPED

### 12.3 `GET /running` (auth)
Current user's running timer or null.

### 12.4 `GET /by-task/{taskId}` (auth)
Paginated entries on a task with total duration.

### 12.5 `PUT /{id}` (auth, owner)
Edit started/ended times manually.

### 12.6 `DELETE /{id}` (auth, owner or project Admin)

---

## 13. LabelController — `/api/labels`

### 13.1 `GET /by-project/{projectId}` (auth, project member)

### 13.2 `POST /` (auth, project Admin/Member)
Request: `{ "projectId":"...","name":"...","color":"..." }`
Unique name per project.

### 13.3 `PUT /{id}` (auth, project Admin/Member)

### 13.4 `DELETE /{id}` (auth, project Admin)
Removes label from all tasks via cascade.

---

## 14. NotificationController — `/api/notifications`

### 14.1 `GET /` (auth)
Query: `?unreadOnly=true&page=1&pageSize=20`
Current user's notifications.

### 14.2 `GET /unread-count` (auth)
`{ "count": 7 }`

### 14.3 `PATCH /{id}/read` (auth, recipient only)

### 14.4 `PATCH /mark-all-read` (auth)

### 14.5 `DELETE /{id}` (auth, recipient only)

---

## 15. DashboardController — `/api/dashboard`

### 15.1 `GET /summary` (auth)
```json
{
  "openTasksAssignedToMe": 12,
  "tasksDueSoon": 3,
  "tasksOverdue": 1,
  "recentActivityCount": 24,
  "myProjectsCount": 4,
  "completedTasksThisWeek": 8,
  "totalTimeTrackedToday": 7200
}
```

### 15.2 `GET /project-stats/{projectId}` (auth, project member)
```json
{
  "totalTasks": 42,
  "completedTasks": 18,
  "tasksByPriority": { "Low":4,"Normal":28,"High":8,"Urgent":2 },
  "tasksByAssignee": [{"userId":"...","userName":"Ada","openTasks":7}],
  "averageCompletionTimeHours": 32.5,
  "tasksCreatedLast7Days": [3,2,5,1,4,6,2]
}
```

---

## 16. ActivityController — `/api/activity`

### 16.1 `GET /by-project/{projectId}` (auth, project member)
Paginated activity feed, newest first.
```json
[
  {
    "id":"...","actorUserName":"Ada L.","actorAvatarUrl":null,
    "action":"Moved","entityType":"Task","entityId":"...",
    "metadata":{"taskTitle":"Fix login bug","fromList":"In Progress","toList":"Done"},
    "createdAt":"..."
  }
]
```

### 16.2 `GET /by-user/{userId}` (auth)
Activity by a specific user (must be visible to caller).

---

## 17. SignalR Hub — `/hubs/board`

### Auth
Bearer token via query string `?access_token=...` (SignalR convention).

### Client methods
- `JoinBoard(boardId: Guid)` — verifies access; adds connection to group `board:{boardId}`; broadcasts `UserJoinedBoard` to group with current user info.
- `LeaveBoard(boardId: Guid)` — removes from group; broadcasts `UserLeftBoard`.

### Server events
- `TaskCreated(task: TaskDto)`
- `TaskUpdated(task: TaskDto)`
- `TaskMoved(event: TaskMovedEvent)` — `{ taskId, fromListId, toListId, position, movedByUserName }`
- `TaskDeleted(taskId: Guid)`
- `ListCreated(list: ListDto)`
- `ListUpdated(list: ListDto)`
- `ListDeleted(listId: Guid)`
- `ListsReordered(orderedListIds: Guid[])`
- `CommentAdded(comment: CommentDto)`
- `UserJoinedBoard(presence: BoardPresenceDto)` — `{ userId, firstName, lastName, avatarUrl, connectionId }`
- `UserLeftBoard(userId: Guid)`

### Authorization in Hub
Override `OnConnectedAsync` to verify user is authenticated. `JoinBoard` method checks user has access to board (project membership or tenant admin).

---

## 18. Health Endpoints

- `GET /health` (anonymous) — 200 if app up.
- `GET /health/ready` (anonymous) — 200 if DB reachable.

---

## 19. Hangfire Dashboard
Mounted at `/hangfire`. Dev: open. Production: protected with basic auth (admin credentials from config).

---

## 20. Quick Reference — Most Critical Endpoints

When building, prioritize getting these working first (they cover 80% of demo value):
1. `POST /auth/register-tenant` — sign up flow
2. `POST /auth/login` — login
3. `GET /workspaces` + `GET /projects` + `GET /boards/{id}/full` — board view
4. `POST /tasks` + `PATCH /tasks/{id}/move` — create + drag
5. SignalR `BoardHub.TaskMoved` — real-time
6. `POST /comments` with `@mentions` — collaboration story

A 3-minute demo video showing those endpoints in action is the deliverable that gets you interviews.
