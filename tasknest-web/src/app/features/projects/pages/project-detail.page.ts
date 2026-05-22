import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { LucidePlus, LucideLayoutDashboard } from '@lucide/angular';
import { ProjectsService } from '../projects.service';
import { BoardsService } from '../../boards/boards.service';
import { ProjectMembersComponent } from '../components/project-members.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { ProjectDetailDto, BoardDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-project-detail-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, ReactiveFormsModule, PageHeaderComponent, EmptyStateComponent, ProjectMembersComponent, LucidePlus, LucideLayoutDashboard],
  template: `
    @if (loading()) {
      <div class="skeleton" style="height: 60px; margin-bottom: 24px;"></div>
    } @else if (project()) {
      <tn-page-header
        [title]="(project()!.icon || '📋') + ' ' + project()!.name"
        [subtitle]="project()!.description ?? null"
      >
        @if (activeTab() === 'boards') {
          <button class="btn btn-primary btn-sm" (click)="openCreateBoard()">
            <svg lucidePlus [size]="14" /> Board
          </button>
        }
      </tn-page-header>

      <!-- Tabs -->
      <div class="tab-nav">
        <button class="tab-btn" [class.active]="activeTab() === 'boards'" (click)="activeTab.set('boards')">
          Board'lar
        </button>
        <button class="tab-btn" [class.active]="activeTab() === 'members'" (click)="activeTab.set('members')">
          Üyeler
        </button>
        @if (isAdmin()) {
          <button class="tab-btn" [class.active]="activeTab() === 'settings'" (click)="activeTab.set('settings')">
            Ayarlar
          </button>
        }
      </div>

      <!-- Boards Tab -->
      @if (activeTab() === 'boards') {
        @if (boardsLoading()) {
          <div class="board-list">
            @for (_ of [1,2,3]; track $index) {
              <div class="skeleton" style="height: 64px;"></div>
            }
          </div>
        } @else if (!boards().length) {
          <tn-empty-state
            title="Bu projede henüz board yok"
            description="Kanban board oluşturarak görevleri yönetmeye başla."
          >
            <div slot="icon">
              <svg lucideLayoutDashboard [size]="40" />
            </div>
            <button class="btn btn-primary btn-sm" (click)="openCreateBoard()">
              <svg lucidePlus [size]="14" /> Board oluştur
            </button>
          </tn-empty-state>
        } @else {
          <div class="board-list">
            @for (board of boards(); track board.id) {
              <a class="board-row" [routerLink]="['/boards', board.id]">
                <div class="board-row-icon">
                  <svg lucideLayoutDashboard [size]="16" />
                </div>
                <span class="board-row-name">{{ board.name }}</span>
                @if (board.description) {
                  <span class="board-row-desc">{{ board.description }}</span>
                }
              </a>
            }
          </div>
        }
      }

      <!-- Members Tab -->
      @if (activeTab() === 'members' && project()) {
        <tn-project-members
          [projectId]="project()!.id"
          [workspaceId]="project()!.workspaceId"
          [members]="project()!.members"
          [isAdmin]="isAdmin()"
          (changed)="reloadProject()"
        />
      }

      <!-- Settings Tab -->
      @if (activeTab() === 'settings' && isAdmin()) {
        <div style="max-width: 480px; margin-top: 8px;">
          <form [formGroup]="settingsForm" (ngSubmit)="saveSettings()">
            <div class="form-group">
              <label class="input-label" for="p-name">Ad</label>
              <input id="p-name" type="text" class="input" formControlName="name" />
            </div>
            <div class="form-group">
              <label class="input-label" for="p-desc">Açıklama</label>
              <textarea id="p-desc" class="input" formControlName="description" rows="3"></textarea>
            </div>
            <button type="submit" class="btn btn-primary btn-sm" [disabled]="savingSettings()">
              {{ savingSettings() ? 'Kaydediliyor...' : 'Kaydet' }}
            </button>
          </form>
        </div>
      }
    }
  `,
  styles: [`
    .tab-nav {
      display: flex;
      border-bottom: 1px solid var(--border-default);
      margin-bottom: var(--space-6);
    }

    .tab-btn {
      padding: var(--space-2) var(--space-4);
      font-size: 14px;
      font-weight: 500;
      color: var(--text-secondary);
      background: none;
      border: none;
      border-bottom: 2px solid transparent;
      cursor: pointer;
      margin-bottom: -1px;
      transition: color 120ms;
      &:hover { color: var(--text-primary); }
      &.active { color: var(--accent); border-bottom-color: var(--accent); }
    }

    .board-list { display: flex; flex-direction: column; gap: var(--space-2); }

    .board-row {
      display: flex;
      align-items: center;
      gap: var(--space-3);
      padding: var(--space-4);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      text-decoration: none;
      color: var(--text-primary);
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
    }

    .board-row-icon {
      width: 32px; height: 32px;
      background: var(--bg-subtle);
      border-radius: var(--radius-md);
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      color: var(--text-secondary);
    }

    .board-row-name { font-size: 14px; font-weight: 500; }

    .board-row-desc {
      font-size: 13px;
      color: var(--text-secondary);
      margin-left: auto;
    }
  `],
})
export class ProjectDetailPage implements OnInit {
  private route          = inject(ActivatedRoute);
  private router         = inject(Router);
  private projectsService = inject(ProjectsService);
  private boardsService  = inject(BoardsService);
  private currentUserSvc = inject(CurrentUserService);
  private dialog         = inject(MatDialog);
  private fb             = inject(FormBuilder);
  private destroyRef     = inject(DestroyRef);

  protected project       = signal<ProjectDetailDto | null>(null);
  protected boards        = signal<BoardDto[]>([]);
  protected loading       = signal(true);
  protected boardsLoading = signal(false);
  protected activeTab     = signal<'boards' | 'members' | 'settings'>('boards');
  protected isAdmin       = signal(false);
  protected savingSettings = signal(false);

  readonly settingsForm = this.fb.nonNullable.group({
    name:        ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('projectId')!;

    this.currentUserSvc.user$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(u => {
      this.isAdmin.set(u?.tenantRole === 'Owner' || u?.tenantRole === 'Admin');
    });

    this.projectsService.loadOne(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: p => {
          this.project.set(p);
          this.settingsForm.patchValue({ name: p.name, description: p.description ?? '' });
          this.loading.set(false);
          this.loadBoards(id);
        },
        error: () => { this.loading.set(false); this.router.navigate(['/workspaces']); },
      });
  }

  protected reloadProject(): void {
    const id = this.route.snapshot.paramMap.get('projectId')!;
    this.projectsService.loadOne(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(p => this.project.set(p));
  }

  private loadBoards(projectId: string): void {
    this.boardsLoading.set(true);
    this.boardsService.loadByProject(projectId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next:  list => { this.boards.set(list); this.boardsLoading.set(false); },
        error: ()   => this.boardsLoading.set(false),
      });
  }

  protected openCreateBoard(): void {
    const projectId = this.project()?.id;
    if (!projectId) return;

    const name = prompt('Board adı:');
    if (!name?.trim()) return;

    this.boardsService.create({ projectId, name: name.trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(board => this.boards.update(list => [...list, board]));
  }

  protected saveSettings(): void {
    if (this.settingsForm.invalid) return;
    // DUR 17'de full implementation
  }
}
