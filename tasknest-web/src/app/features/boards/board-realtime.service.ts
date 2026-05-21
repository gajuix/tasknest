import { Injectable, inject } from '@angular/core';
import { Subject } from 'rxjs';
import {
  HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel,
} from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { TokenService } from '../../core/auth/token.service';
import { ToastService } from '../../shared/components/toast/toast.service';
import {
  TaskDto, TaskMovedEvent,
  ListWithTasksDto, ListDto,
  CommentDto, BoardPresenceEvent,
} from '../../shared/types/api-types';

@Injectable({ providedIn: 'root' })
export class BoardRealtimeService {
  private readonly tokenService = inject(TokenService);
  private readonly toast        = inject(ToastService);

  private connection: HubConnection | null = null;
  private currentBoardId: string | null = null;

  // ── Event Subjects ────────────────────────────────────────────────────────
  private readonly _taskCreated$     = new Subject<TaskDto>();
  private readonly _taskUpdated$     = new Subject<TaskDto>();
  private readonly _taskMoved$       = new Subject<TaskMovedEvent>();
  private readonly _taskDeleted$     = new Subject<string>();
  private readonly _listCreated$     = new Subject<ListWithTasksDto>();
  private readonly _listUpdated$     = new Subject<ListDto>();
  private readonly _listDeleted$     = new Subject<string>();
  private readonly _listsReordered$  = new Subject<string[]>();
  private readonly _commentAdded$    = new Subject<CommentDto>();
  private readonly _userJoined$      = new Subject<BoardPresenceEvent>();
  private readonly _userLeft$        = new Subject<BoardPresenceEvent>();

  // ── Public Observables ───────────────────────────────────────────────────
  readonly taskCreated$    = this._taskCreated$.asObservable();
  readonly taskUpdated$    = this._taskUpdated$.asObservable();
  readonly taskMoved$      = this._taskMoved$.asObservable();
  readonly taskDeleted$    = this._taskDeleted$.asObservable();
  readonly listCreated$    = this._listCreated$.asObservable();
  readonly listUpdated$    = this._listUpdated$.asObservable();
  readonly listDeleted$    = this._listDeleted$.asObservable();
  readonly listsReordered$ = this._listsReordered$.asObservable();
  readonly commentAdded$   = this._commentAdded$.asObservable();
  readonly userJoined$     = this._userJoined$.asObservable();
  readonly userLeft$       = this._userLeft$.asObservable();

  // ── Connection ────────────────────────────────────────────────────────────

  async connect(): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) return;
    if (this.connection?.state === HubConnectionState.Connecting) return;

    this.connection = new HubConnectionBuilder()
      .withUrl(environment.signalRHubUrl, {
        accessTokenFactory: () => this.tokenService.getAccessToken() ?? '',
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();

    this.registerHandlers();
    this.registerConnectionEvents();

    try {
      await this.connection.start();
    } catch (err) {
      console.warn('SignalR bağlantısı kurulamadı:', err);
    }
  }

  async joinBoard(boardId: string): Promise<void> {
    if (!this.isConnected()) return;

    if (this.currentBoardId && this.currentBoardId !== boardId) {
      await this.leaveBoard(this.currentBoardId);
    }

    try {
      await this.connection!.invoke('JoinBoard', boardId);
      this.currentBoardId = boardId;
    } catch (err) {
      console.warn('Board join başarısız:', err);
    }
  }

  async leaveBoard(boardId: string): Promise<void> {
    if (!this.isConnected()) return;
    try {
      await this.connection!.invoke('LeaveBoard', boardId);
    } catch {
      // Bağlantı kopuksa sessizce geç
    }
    if (this.currentBoardId === boardId) this.currentBoardId = null;
  }

  async disconnect(): Promise<void> {
    await this.connection?.stop();
    this.connection = null;
    this.currentBoardId = null;
  }

  private isConnected(): boolean {
    return this.connection?.state === HubConnectionState.Connected;
  }

  // ── Event Handlers ────────────────────────────────────────────────────────

  private registerHandlers(): void {
    const c = this.connection!;

    c.on('TaskCreated',     (task: TaskDto)          => this._taskCreated$.next(task));
    c.on('TaskUpdated',     (task: TaskDto)          => this._taskUpdated$.next(task));
    c.on('TaskMoved',       (ev: TaskMovedEvent)     => this._taskMoved$.next(ev));
    c.on('TaskDeleted',     (taskId: string)         => this._taskDeleted$.next(taskId));
    c.on('ListCreated',     (list: ListWithTasksDto) => this._listCreated$.next(list));
    c.on('ListUpdated',     (list: ListDto)          => this._listUpdated$.next(list));
    c.on('ListDeleted',     (listId: string)         => this._listDeleted$.next(listId));
    c.on('ListsReordered',  (ids: string[])          => this._listsReordered$.next(ids));
    c.on('CommentAdded',    (comment: CommentDto)    => this._commentAdded$.next(comment));
    c.on('UserJoinedBoard', (ev: BoardPresenceEvent) => this._userJoined$.next(ev));
    c.on('UserLeftBoard',   (ev: BoardPresenceEvent) => this._userLeft$.next(ev));
  }

  private registerConnectionEvents(): void {
    const c = this.connection!;

    c.onreconnecting(() => {
      this.toast.info('Gerçek zamanlı bağlantı yeniden kuruluyor...');
    });

    c.onreconnected(async () => {
      this.toast.success('Bağlantı yeniden kuruldu.');
      if (this.currentBoardId) {
        await this.joinBoard(this.currentBoardId);
      }
    });

    c.onclose(() => {
      this.toast.warning('Gerçek zamanlı bağlantı kesildi. Sayfayı yenileyebilirsiniz.');
    });
  }
}
