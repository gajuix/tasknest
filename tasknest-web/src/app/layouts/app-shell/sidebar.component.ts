import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AsyncPipe } from '@angular/common';
import {
  LucideLayoutDashboard, LucideBell, LucideUsers,
  LucideSettings, LucideLayers, LucideCheckSquare,
  LucideChevronLeft, LucideChevronRight, LucideChevronDown,
  LucideFolderKanban,
} from '@lucide/angular';
import { CurrentUserService } from '../../core/current-user/current-user.service';
import { WorkspacesService } from '../../features/workspaces/workspaces.service';
import { ProjectsService } from '../../features/projects/projects.service';
import { WorkspaceDto } from '../../shared/types/api-types';

@Component({
  selector: 'tn-sidebar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, RouterLinkActive, AsyncPipe,
    LucideLayoutDashboard, LucideBell, LucideUsers, LucideSettings,
    LucideLayers, LucideCheckSquare, LucideChevronLeft, LucideChevronRight,
    LucideChevronDown, LucideFolderKanban,
  ],
  template: `
    <nav class="sidebar" [class.collapsed]="collapsed()">

      <!-- Üst nav linkleri -->
      <ul class="nav-list">
        <li>
          <a routerLink="/dashboard" routerLinkActive="active" class="nav-item"
             [attr.title]="collapsed() ? 'Gösterge Paneli' : null">
            <svg lucideLayoutDashboard [size]="18" class="nav-icon" />
            @if (!collapsed()) { <span>Gösterge Paneli</span> }
          </a>
        </li>
        <li>
          <a routerLink="/tasks/my" routerLinkActive="active" class="nav-item"
             [attr.title]="collapsed() ? 'Görevlerim' : null">
            <svg lucideCheckSquare [size]="18" class="nav-icon" />
            @if (!collapsed()) { <span>Görevlerim</span> }
          </a>
        </li>
        <li>
          <a routerLink="/notifications" routerLinkActive="active" class="nav-item"
             [attr.title]="collapsed() ? 'Bildirimler' : null">
            <svg lucideBell [size]="18" class="nav-icon" />
            @if (!collapsed()) { <span>Bildirimler</span> }
          </a>
        </li>
      </ul>

      <div class="nav-separator"></div>

      <!-- Workspace listesi -->
      @if (!collapsed()) {
        <div class="nav-section-label">Çalışma Alanları</div>
      }
      <ul class="nav-list">
        <li>
          <a routerLink="/workspaces" routerLinkActive="active"
             [routerLinkActiveOptions]="{exact: true}"
             class="nav-item"
             [attr.title]="collapsed() ? 'Çalışma Alanları' : null">
            <svg lucideLayers [size]="18" class="nav-icon" />
            @if (!collapsed()) { <span>Tüm Alanlar</span> }
          </a>
        </li>

        <!-- Aktif workspace'in projeleri -->
        @if (!collapsed() && currentWorkspace()) {
          <li class="workspace-projects">
            <button class="nav-item nav-expand-btn" (click)="toggleProjects()">
              <div class="ws-dot" [style.background]="currentWorkspace()!.color || '#94A3B8'"></div>
              <span class="truncate">{{ currentWorkspace()!.name }}</span>
              <svg lucideChevronDown [size]="14" class="expand-icon"
                   [style.transform]="projectsExpanded() ? 'rotate(180deg)' : 'none'" />
            </button>

            @if (projectsExpanded()) {
              <ul class="project-list">
                @for (p of projects(); track p.id) {
                  <li>
                    <a [routerLink]="['/projects', p.id]" routerLinkActive="active" class="project-item">
                      <span class="project-icon">{{ p.icon || '📋' }}</span>
                      <span class="truncate">{{ p.name }}</span>
                    </a>
                  </li>
                }
                @if (!projects().length) {
                  <li class="project-empty">Henüz proje yok</li>
                }
              </ul>
            }
          </li>
        }
      </ul>

      <div class="nav-separator"></div>

      <!-- Admin-only bölümü -->
      @if (isAdminOrOwner()) {
        <ul class="nav-list">
          <li>
            <a routerLink="/members" routerLinkActive="active" class="nav-item"
               [attr.title]="collapsed() ? 'Üyeler' : null">
              <svg lucideUsers [size]="18" class="nav-icon" />
              @if (!collapsed()) { <span>Üyeler</span> }
            </a>
          </li>
        </ul>
      }

      <ul class="nav-list">
        <li>
          <a routerLink="/settings" routerLinkActive="active" class="nav-item"
             [attr.title]="collapsed() ? 'Ayarlar' : null">
            <svg lucideSettings [size]="18" class="nav-icon" />
            @if (!collapsed()) { <span>Ayarlar</span> }
          </a>
        </li>
      </ul>

      <!-- Collapse toggle -->
      <button class="collapse-btn" (click)="collapseToggle.emit()" [attr.title]="collapsed() ? 'Genişlet' : 'Daralt'">
        @if (collapsed()) {
          <svg lucideChevronRight [size]="16" />
        } @else {
          <svg lucideChevronLeft [size]="16" />
        }
      </button>
    </nav>
  `,
  styles: [`
    .sidebar {
      width: var(--sidebar-width);
      min-height: calc(100vh - var(--topbar-height));
      border-right: 1px solid var(--border-default);
      background: var(--bg-page);
      display: flex;
      flex-direction: column;
      padding: var(--space-3) 0 var(--space-3);
      transition: width 200ms ease;
      flex-shrink: 0;
      position: sticky;
      top: var(--topbar-height);
      overflow: hidden;
    }

    .sidebar.collapsed { width: var(--sidebar-collapsed-width); }

    .nav-list {
      list-style: none;
      padding: 0 var(--space-2);
      margin: 0;
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .nav-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 7px var(--space-2);
      border-radius: var(--radius-md);
      font-size: 14px;
      font-weight: 500;
      color: var(--text-secondary);
      text-decoration: none;
      transition: background 120ms ease, color 120ms ease;
      white-space: nowrap;
      width: 100%;
      border: none;
      background: none;
      cursor: pointer;
      text-align: left;

      &:hover { background: var(--bg-subtle); color: var(--text-primary); }

      &.active {
        background: var(--accent-subtle);
        color: var(--accent);
        border-left: 2px solid var(--accent);
        padding-left: calc(var(--space-2) - 2px);
      }
    }

    .nav-icon { flex-shrink: 0; color: currentColor; }

    .nav-separator {
      height: 1px;
      background: var(--border-subtle);
      margin: var(--space-2) var(--space-3);
    }

    .nav-section-label {
      padding: var(--space-2) var(--space-4) var(--space-1);
      font-size: 11px;
      font-weight: 600;
      color: var(--text-tertiary);
      text-transform: uppercase;
      letter-spacing: 0.05em;
    }

    .nav-expand-btn {
      .expand-icon { margin-left: auto; transition: transform 200ms ease; }
    }

    .ws-dot {
      width: 8px; height: 8px;
      border-radius: 50%;
      flex-shrink: 0;
    }

    .workspace-projects { margin-top: 2px; }

    .project-list {
      list-style: none;
      padding: 0 0 0 var(--space-4);
      margin: 2px 0 0;
    }

    .project-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 5px var(--space-2);
      border-radius: var(--radius-md);
      font-size: 13px;
      color: var(--text-secondary);
      text-decoration: none;
      transition: background 120ms ease, color 120ms ease;

      &:hover { background: var(--bg-subtle); color: var(--text-primary); }
      &.active { color: var(--accent); background: var(--accent-subtle); }
    }

    .project-icon { font-size: 12px; flex-shrink: 0; }
    .project-empty { padding: 6px var(--space-2); font-size: 12px; color: var(--text-tertiary); }

    .collapse-btn {
      margin: auto var(--space-2) var(--space-2);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: var(--space-2);
      border-radius: var(--radius-md);
      border: none;
      background: none;
      color: var(--text-tertiary);
      cursor: pointer;
      transition: background 120ms ease, color 120ms ease;

      &:hover { background: var(--bg-subtle); color: var(--text-primary); }
    }

    .truncate { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; flex: 1; min-width: 0; }
  `],
})
export class SidebarComponent implements OnInit {
  collapsed     = input<boolean>(false);
  collapseToggle = output<void>();

  private currentUserService = inject(CurrentUserService);
  private workspacesService  = inject(WorkspacesService);
  private projectsService    = inject(ProjectsService);
  private destroyRef         = inject(DestroyRef);

  protected currentWorkspace  = signal<WorkspaceDto | null>(null);
  protected projects          = signal<import('../../shared/types/api-types').ProjectDto[]>([]);
  protected projectsExpanded  = signal(true);
  protected isAdminOrOwner    = signal(false);

  ngOnInit(): void {
    this.currentUserService.user$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(user => {
        this.isAdminOrOwner.set(
          user?.tenantRole === 'Owner' || user?.tenantRole === 'Admin'
        );
      });

    this.workspacesService.currentWorkspaceId$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(id => {
        const ws = id ? this.workspacesService.workspaces.find(w => w.id === id) ?? null : null;
        this.currentWorkspace.set(ws);
        if (id) this.loadProjects(id);
        else this.projects.set([]);
      });

    this.workspacesService.workspaces$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => {
        const id = this.workspacesService.currentWorkspaceId;
        const ws = id ? list.find(w => w.id === id) ?? null : null;
        this.currentWorkspace.set(ws);
      });
  }

  private loadProjects(workspaceId: string): void {
    const cached = this.projectsService.getByWorkspace(workspaceId);
    this.projects.set(cached);
    this.projectsService.loadByWorkspace(workspaceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.projects.set(list));
  }

  protected toggleProjects(): void {
    this.projectsExpanded.update(v => !v);
  }
}
