import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, EMPTY, Observable, catchError, tap } from 'rxjs';
import { ApiConfig } from '../../core/http/api-config';
import { ToastService } from '../../shared/components/toast/toast.service';
import {
  BoardDto, BoardFullDto, CreateBoardDto, UpdateBoardDto,
  ListWithTasksDto, CreateListDto,
  TaskDto, MoveTaskDto, TaskMovedEvent,
} from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class BoardsService {
  private readonly http  = inject(HttpClient);
  private readonly api   = inject(ApiConfig);
  private readonly toast = inject(ToastService);

  private readonly _currentBoard$ = new BehaviorSubject<BoardFullDto | null>(null);
  readonly currentBoard$ = this._currentBoard$.asObservable();

  get currentBoard(): BoardFullDto | null { return this._currentBoard$.value; }

  // ── API Methods ──────────────────────────────────────────────────────────────

  loadByProject(projectId: string): Observable<BoardDto[]> {
    return this.http.get<BoardDto[]>(`${this.api.baseUrl}/api/boards/by-project/${projectId}`);
  }

  loadFull(boardId: string): Observable<BoardFullDto> {
    return this.http.get<BoardFullDto>(`${this.api.baseUrl}/api/boards/${boardId}/full`).pipe(
      tap(board => this._currentBoard$.next(board))
    );
  }

  create(dto: CreateBoardDto): Observable<BoardDto> {
    return this.http.post<BoardDto>(`${this.api.baseUrl}/api/boards`, dto);
  }

  createList(dto: CreateListDto): Observable<ListWithTasksDto> {
    return this.http.post<ListWithTasksDto>(`${this.api.baseUrl}/api/lists`, dto).pipe(
      tap(list => this.applyListCreated(list))
    );
  }

  createTask(listId: string, title: string): Observable<TaskDto> {
    return this.http.post<TaskDto>(`${this.api.baseUrl}/api/tasks`, { listId, title }).pipe(
      tap(task => this.applyTaskCreated(task))
    );
  }

  // ── Snapshot / Rollback Helpers ───────────────────────────────────────────

  /** Mevcut board durumunu derin kopyalar (CDK mutation öncesi çağrılmalı). */
  snapshotBoard(): BoardFullDto | null {
    const b = this._currentBoard$.value;
    return b ? (JSON.parse(JSON.stringify(b)) as BoardFullDto) : null;
  }

  /**
   * CDK dizi mutation'larından sonra BehaviorSubject'i yeni nesne referansıyla
   * yeniden yayar. OnPush change detection'ı tetikler.
   */
  notifyBoardChanged(): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l => ({ ...l, tasks: [...l.tasks] })),
    });
  }

  /**
   * Drag-drop sonrası çağrılır. CDK zaten dizi manipulation yaptı.
   * API başarısız olursa snapshot ile rollback yapılır.
   */
  /**
   * Drag-drop sonrası çağrılır. Observable döner — zincirlenebilir.
   * Hata durumunda snapshot ile rollback yapılır.
   */
  moveTask(taskId: string, dto: MoveTaskDto, snapshot: BoardFullDto | null): Observable<void> {
    this.notifyBoardChanged();
    return this.http.patch<void>(`${this.api.baseUrl}/api/tasks/${taskId}/move`, dto).pipe(
      catchError(() => {
        if (snapshot) this._currentBoard$.next(snapshot);
        this.toast.error('Görev taşınamadı, değişiklik geri alındı.');
        return EMPTY;
      })
    );
  }

  clearBoard(): void {
    this._currentBoard$.next(null);
  }

  // ── Local Mutation Methods (SignalR + optimistic) ─────────────────────────

  applyTaskCreated(task: TaskDto): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: task zaten herhangi bir listede varsa tekrar ekleme
    const alreadyExists = b.lists.some(l => l.tasks.some(t => t.id === task.id));
    if (alreadyExists) return;

    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l =>
        l.id === task.listId
          ? { ...l, tasks: [...l.tasks, task].sort((a, c) => a.position - c.position) }
          : l
      ),
    });
  }

  applyTaskUpdated(task: TaskDto): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: updatedAt aynıysa state zaten güncel
    const existing = b.lists.flatMap(l => l.tasks).find(t => t.id === task.id);
    if (existing && existing.createdAt === task.createdAt &&
        JSON.stringify(existing) === JSON.stringify(task)) return;

    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l => ({
        ...l,
        tasks: l.tasks.map(t => (t.id === task.id ? task : t)),
      })),
    });
  }

  applyTaskMoved(ev: TaskMovedEvent): void {
    const b = this._currentBoard$.value;
    if (!b) return;

    // Idempotent: task zaten hedef listede ve aynı pozisyondaysa işlem yapma
    const targetList = b.lists.find(l => l.id === ev.toListId);
    const taskInTarget = targetList?.tasks.find(t => t.id === ev.taskId);
    if (taskInTarget && Math.abs(taskInTarget.position - ev.newPosition) < 0.0001) return;

    let movedTask: TaskDto | undefined;
    const listsWithoutTask = b.lists.map(l => {
      const found = l.tasks.find(t => t.id === ev.taskId);
      if (found) movedTask = found;
      return { ...l, tasks: l.tasks.filter(t => t.id !== ev.taskId) };
    });

    if (!movedTask) return;

    const updatedTask = { ...movedTask, listId: ev.toListId, position: ev.newPosition };
    this._currentBoard$.next({
      ...b,
      lists: listsWithoutTask.map(l =>
        l.id === ev.toListId
          ? { ...l, tasks: [...l.tasks, updatedTask].sort((a, c) => a.position - c.position) }
          : l
      ),
    });
  }

  applyTaskDeleted(taskId: string): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: task zaten yoksa return
    const exists = b.lists.some(l => l.tasks.some(t => t.id === taskId));
    if (!exists) return;

    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l => ({ ...l, tasks: l.tasks.filter(t => t.id !== taskId) })),
    });
  }

  applyListCreated(list: ListWithTasksDto | (ListWithTasksDto & { tasks?: TaskDto[] })): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: liste zaten varsa return
    if (b.lists.some(l => l.id === (list as ListWithTasksDto).id)) return;

    const newList: ListWithTasksDto = { ...(list as ListWithTasksDto), tasks: (list as any).tasks ?? [] };
    this._currentBoard$.next({
      ...b,
      lists: [...b.lists, newList].sort((a, c) => a.position - c.position),
    });
  }

  applyListUpdated(list: ListWithTasksDto): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: güncel hali zaten bu ise return
    const existing = b.lists.find(l => l.id === list.id);
    if (!existing) return;

    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l => (l.id === list.id ? { ...l, ...list } : l)),
    });
  }

  applyListDeleted(listId: string): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    // Idempotent: liste zaten yoksa return
    if (!b.lists.some(l => l.id === listId)) return;

    this._currentBoard$.next({
      ...b,
      lists: b.lists.filter(l => l.id !== listId),
    });
  }

  applyCommentAdded(taskId: string): void {
    const b = this._currentBoard$.value;
    if (!b) return;
    this._currentBoard$.next({
      ...b,
      lists: b.lists.map(l => ({
        ...l,
        tasks: l.tasks.map(t =>
          t.id === taskId ? { ...t, commentCount: t.commentCount + 1 } : t
        ),
      })),
    });
  }
}
