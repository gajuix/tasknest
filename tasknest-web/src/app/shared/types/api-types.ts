// ─── API Types ────────────────────────────────────────────────────────────────
// Backend DTO'larının TypeScript karşılıkları.
// JSON camelCase → TypeScript camelCase (ASP.NET Core varsayılan serializasyonu).

import { ActivityAction, MembershipRole, NotificationType, ProjectStatus, TaskPriority, TenantRole } from './enums';
export type { PagedResult } from './paged-result';

// ── Auth ──────────────────────────────────────────────────────────────────────

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterTenantRequest {
  companyName: string;
  slug: string;
  ownerEmail: string;
  ownerPassword: string;
  ownerFirstName: string;
  ownerLastName: string;
}

export interface AcceptInvitationRequest {
  token: string;
  firstName: string;
  lastName: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

/** Backend: AuthResultDto */
export interface AuthResult {
  accessToken: string;
  refreshToken: string;
  user: UserInfo;
}

/** Backend: RegisterTenantResultDto */
export interface RegisterTenantResult {
  accessToken: string;
  refreshToken: string;
  user: UserInfo;
  tenant: TenantInfo;
}

/** Backend: UserInfoDto */
export interface UserInfo {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  tenantRole: TenantRole;
  tenantId: string;
  tenantSlug: string;
  tenantCompanyName: string;
  avatarUrl: string;
}

/** Backend: TenantDto */
export interface TenantInfo {
  id: string;
  companyName: string;
  slug: string;
  plan: string;
}

/** Backend: InvitationDetailsDto */
export interface InvitationDetails {
  email: string;
  firstName: string;
  lastName: string;
  tenantRole: TenantRole;
  tenantCompanyName: string;
  expiresAt: string;
}

// ── User ──────────────────────────────────────────────────────────────────────

export interface UserDto {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  avatarUrl: string;
  tenantRole: TenantRole;
  username: string;
  isActive: boolean;
  lastLoginAt?: string | null;
  createdAt: string;
}

export interface UpdateUserDto {
  firstName: string;
  lastName: string;
}

export interface InviteUserDto {
  email: string;
  firstName: string;
  lastName: string;
  tenantRole: TenantRole;
}

export interface InvitationCreatedDto {
  invitationId: string;
  email: string;
  expiresAt: string;
  rawToken: string;
}

export interface AssignTaskDto {
  assigneeUserId: string | null;
}

export interface UpdateAssigneesDto {
  assigneeUserIds: string[];
}

export interface AssigneeDto {
  userId: string;
  firstName: string;
  lastName: string;
  avatarUrl: string;
}

export interface UpdateUserProfileDto {
  firstName: string;
  lastName: string;
}

export interface InvitationDto {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  tenantRole: TenantRole;
  status: 'Pending' | 'Accepted' | 'Expired' | 'Cancelled';
  expiresAt: string;
  createdAt: string;
}

// ── Workspace ─────────────────────────────────────────────────────────────────

export interface WorkspaceDto {
  id: string;
  name: string;
  description?: string;
  color?: string;
  myRole: string;
  memberCount: number;
  projectCount: number;
  createdAt: string;
}

export interface WorkspaceDetailDto extends WorkspaceDto {
  members: WorkspaceMemberDto[];
}

export interface WorkspaceMemberDto {
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  avatarUrl: string;
  role: MembershipRole;
  joinedAt: string;
}

export interface CreateWorkspaceDto {
  name: string;
  description?: string;
  color?: string;
}

export interface UpdateWorkspaceDto {
  name: string;
  description?: string;
  color?: string;
}

export interface AddWorkspaceMemberDto {
  userId: string;
  role: MembershipRole;
}

export interface AddProjectMemberDto {
  userId: string;
  role: MembershipRole;
}

export interface UpdateMemberRoleDto {
  role: MembershipRole;
}

export interface UpdateProjectDto {
  name: string;
  description?: string;
  color?: string;
  icon?: string;
  status: ProjectStatus;
  startDate?: string;
  endDate?: string;
}

// ── Project ───────────────────────────────────────────────────────────────────

export interface ProjectDto {
  id: string;
  workspaceId: string;
  name: string;
  description?: string;
  color?: string;
  icon?: string;
  status: ProjectStatus;
  startDate?: string;
  endDate?: string;
  myRole: string;
  memberCount: number;
  boardCount: number;
  createdAt: string;
}

export interface ProjectDetailDto extends ProjectDto {
  members: ProjectMemberDto[];
}

export interface ProjectMemberDto {
  userId: string;
  firstName: string;
  lastName: string;
  email: string;
  avatarUrl: string;
  role: MembershipRole;
  joinedAt: string;
}

export interface CreateProjectDto {
  workspaceId: string;
  name: string;
  description?: string;
  color?: string;
  icon?: string;
}

// ── Board ─────────────────────────────────────────────────────────────────────

export interface BoardDto {
  id: string;
  projectId: string;
  name: string;
  description?: string;
  position: number;
  createdAt: string;
}

export interface BoardFullDto {
  id: string;
  projectId: string;
  name: string;
  description?: string;
  lists: ListWithTasksDto[];
}

// ── List ──────────────────────────────────────────────────────────────────────

export interface ListDto {
  id: string;
  boardId: string;
  name: string;
  color?: string;
  position: number;
  wipLimit?: number;
  taskCount: number;
}

export interface ListWithTasksDto extends ListDto {
  tasks: TaskDto[];
}

// ── Task ──────────────────────────────────────────────────────────────────────

export interface TaskDto {
  id: string;
  listId: string;
  projectId: string;
  title: string;
  description?: string;
  position: number;
  priority: TaskPriority;
  dueDate?: string;
  isCompleted: boolean;
  completedAt?: string;
  estimatedMinutes: number;
  assigneeUserId?: string;
  assignee?: AssigneeDto;   // backward compat — ilk atanan (tek kişi)
  assignees: AssigneeDto[]; // tüm atananlar (çoklu atama)
  labels: LabelDto[];
  subtaskCount: number;
  completedSubtaskCount: number;
  commentCount: number;
  attachmentCount: number;
  createdAt: string;
  createdByUserId: string;
}

export interface TaskDetailDto extends TaskDto {
  subtasks: SubtaskDto[];
  comments: CommentDto[];
  attachments: AttachmentDto[];
  timeEntries: TimeEntryDto[];
}

export interface CreateTaskDto {
  listId: string;
  title: string;
  description?: string;
  priority?: TaskPriority;
  dueDate?: string;
  assigneeUserId?: string;
  labelIds?: string[];
  estimatedMinutes?: number;
}

export interface UpdateTaskDto {
  title: string;
  description?: string;
  priority: TaskPriority;
  dueDate?: string;
  estimatedMinutes: number;
}

export interface MoveTaskDto {
  targetListId: string;
  afterTaskId?: string | null;
  beforeTaskId?: string | null;
}

// ── Label ─────────────────────────────────────────────────────────────────────

export interface LabelDto {
  id: string;
  projectId: string;
  name: string;
  color: string;
}

// ── Subtask ───────────────────────────────────────────────────────────────────

export interface SubtaskDto {
  id: string;
  taskItemId: string;
  title: string;
  isCompleted: boolean;
  position: number;
}

// ── Comment ───────────────────────────────────────────────────────────────────

export interface CommentDto {
  id: string;
  taskItemId: string;
  body: string;
  authorUserId: string;
  authorFirstName: string;
  authorLastName: string;
  authorAvatarUrl: string;
  isEdited: boolean;
  replyToCommentId?: string;
  createdAt: string;
  updatedAt: string;
}

export interface CreateCommentDto {
  taskItemId: string;
  body: string;
  replyToCommentId?: string;
}

// ── Attachment ────────────────────────────────────────────────────────────────

export interface AttachmentDto {
  id: string;
  taskItemId: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  downloadUrl: string;
  uploadedByUserId: string;
  createdAt: string;
}

// ── Time Entry ────────────────────────────────────────────────────────────────

export interface TimeEntryDto {
  id: string;
  taskItemId: string;
  userId: string;
  startedAt: string;
  endedAt?: string;
  durationSeconds: number;
  note?: string;
  isRunning: boolean;
}

export interface StartTimeEntryDto {
  taskItemId: string;
  note?: string;
}

export interface TimeEntrySummaryDto {
  totalCount: number;
  totalSeconds: number;
  entries: TimeEntryDto[];
}

// ── Notification ──────────────────────────────────────────────────────────────

export interface NotificationDto {
  id: string;
  type: NotificationType;
  title: string;
  body: string;
  link?: string;
  isRead: boolean;
  readAt?: string;
  relatedTaskItemId?: string;
  relatedProjectId?: string;
  actorUserId?: string;
  actorFirstName?: string;
  actorLastName?: string;
  actorAvatarUrl?: string;
  createdAt: string;
}

// ── Activity ──────────────────────────────────────────────────────────────────

export interface ActivityLogDto {
  id: string;
  actorUserId: string;
  actorFirstName: string;
  actorLastName: string;
  actorAvatarUrl: string;
  action: ActivityAction;
  entityType: string;
  entityId: string;
  contextProjectId?: string;
  contextWorkspaceId?: string;
  metadataJson?: string;
  createdAt: string;
}

// ── Board ─────────────────────────────────────────────────────────────────────

export interface CreateBoardDto {
  projectId: string;
  name: string;
  description?: string | null;
}

export interface UpdateBoardDto {
  name: string;
  description?: string | null;
}

export interface CreateSubtaskDto { taskItemId: string; title: string; }
export interface UpdateSubtaskDto { title: string; }
export interface CompleteSubtaskDto { isCompleted: boolean; }
export interface UpdateCommentDto { body: string; }
export interface AttachmentUploadResponseDto {
  id: string; fileName: string; contentType: string; sizeBytes: number; downloadUrl: string;
}
export interface NotificationUnreadCountDto { count: number; }

export interface CreateListDto {
  boardId: string;
  name: string;
  color?: string;
  wipLimit?: number;
}

export interface UpdateListDto {
  name: string;
  color?: string;
  wipLimit?: number;
}

// ── SignalR Events ────────────────────────────────────────────────────────────

export interface TaskMovedEvent {
  taskId: string;
  fromListId: string;
  toListId: string;
  newPosition: number;
  movedByUserId: string;
  movedByName: string;
}

export interface BoardPresenceEvent {
  userId: string;
  firstName: string;
  lastName: string;
  avatarUrl: string;
}

// ── Error Response ────────────────────────────────────────────────────────────

export interface ApiError {
  errorCode: string;
  message: string;
  errors?: Record<string, string[]>;
}
