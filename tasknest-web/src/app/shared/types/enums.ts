// Backend Core/Enums karşılıkları

export type TenantRole = 'Owner' | 'Admin' | 'Member';
export type MembershipRole = 'Admin' | 'Member';
export type TaskPriority = 'Low' | 'Normal' | 'High' | 'Urgent'; // backend: TaskPriority enum
export type ProjectStatus = 'Active' | 'Archived' | 'Completed';
export type NotificationType =
  | 'Mention'
  | 'Assigned'
  | 'Unassigned'
  | 'TaskDueSoon'
  | 'TaskOverdue'
  | 'CommentReply'
  | 'AddedToProject'
  | 'AddedToWorkspace';
export type ActivityAction =
  | 'Created'
  | 'Updated'
  | 'Deleted'
  | 'Moved'
  | 'Assigned'
  | 'Unassigned'
  | 'Completed'
  | 'Reopened'
  | 'CommentAdded'
  | 'CommentDeleted'
  | 'LabelAdded'
  | 'LabelRemoved'
  | 'MemberAdded'
  | 'MemberRemoved';
