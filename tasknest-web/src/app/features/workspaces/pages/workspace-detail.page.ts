import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { LucidePlus, LucideSettings } from '@lucide/angular';
import { WorkspacesService } from '../workspaces.service';
import { ProjectsService } from '../../projects/projects.service';
import { CreateProjectDialogComponent } from '../../projects/components/create-project-dialog.component';
import { ProjectCardComponent } from '../../projects/components/project-card.component';
import { WorkspaceMembersComponent } from '../components/workspace-members.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { WorkspaceDetailDto, ProjectDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-workspace-detail-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, ReactiveFormsModule,
    PageHeaderComponent, EmptyStateComponent,
    ProjectCardComponent, WorkspaceMembersComponent,
    LucidePlus, LucideSettings,
  ],
  template: `
    @if (loading()) {
      <div class="skeleton" style="height: 60px; margin-bottom: 24px;"></div>
    } @else if (workspace()) {
      <tn-page-header
        [title]="workspace()!.name"
        [subtitle]="workspace()!.description ?? null"
      >
        <button class="btn btn-secondary btn-sm" [routerLink]="['/workspaces', workspace()!.id, 'settings']">
          <svg lucideSettings [size]="14" />
        </button>
        <button class="btn btn-primary btn-sm" (click)="openCreateProject()">
          <svg lucidePlus [size]="14" /> Proje
        </button>
      </tn-page-header>

      <!-- Tabs -->
      <div class="tab-nav">
        <button class="tab-btn" [class.active]="activeTab() === 'projects'" (click)="activeTab.set('projects')">
          Projeler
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

      <!-- Projects Tab -->
      @if (activeTab() === 'projects') {
        @if (projectsLoading()) {
          <div class="project-grid">
            @for (_ of [1,2,3]; track $index) {
              <div class="skeleton" style="height: 130px;"></div>
            }
          </div>
        } @else if (!projects().length) {
          <tn-empty-state
            title="Bu çalışma alanında henüz proje yok"
            description="Ekibin için bir proje oluştur."
          >
            <div slot="icon">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24"
                   stroke-width="1.5" stroke="currentColor" style="width:40px;height:40px;">
                <path stroke-linecap="round" stroke-linejoin="round"
                  d="M2.25 12.75V12A2.25 2.25 0 0 1 4.5 9.75h15A2.25 2.25 0 0 1 21.75 12v.75m-8.69-6.44-2.12-2.12a1.5 1.5 0 0 0-1.061-.44H4.5A2.25 2.25 0 0 0 2.25 6v8.25" />
              </svg>
            </div>
            <button class="btn btn-primary btn-sm" (click)="openCreateProject()">
              <svg lucidePlus [size]="14" /> Proje oluştur
            </button>
          </tn-empty-state>
        } @else {
          <div class="project-grid">
            @for (p of projects(); track p.id) {
              <tn-project-card [project]="p" />
            }
          </div>
        }
      }

      <!-- Members Tab -->
      @if (activeTab() === 'members' && workspace()) {
        <tn-workspace-members
          [workspaceId]="workspace()!.id"
          [members]="workspace()!.members"
          [isAdmin]="isAdmin()"
          (changed)="reloadWorkspace()"
        />
      }

      <!-- Settings Tab -->
      @if (activeTab() === 'settings' && isAdmin()) {
        <div style="max-width: 480px; margin-top: 8px;">
          <form [formGroup]="settingsForm" (ngSubmit)="saveSettings()">
            <div class="form-group">
              <label class="input-label" for="ws-edit-name">Ad</label>
              <input id="ws-edit-name" type="text" class="input" formControlName="name" />
            </div>
            <div class="form-group">
              <label class="input-label" for="ws-edit-desc">Açıklama</label>
              <textarea id="ws-edit-desc" class="input" formControlName="description" rows="3"></textarea>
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
      gap: 0;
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

    .project-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }

    @media (max-width: 1024px) {
      .project-grid { grid-template-columns: repeat(2, 1fr); }
    }
  `],
})
export class WorkspaceDetailPage implements OnInit {
  private route             = inject(ActivatedRoute);
  private router            = inject(Router);
  private workspacesService = inject(WorkspacesService);
  private projectsService   = inject(ProjectsService);
  private currentUserSvc    = inject(CurrentUserService);
  private dialog            = inject(MatDialog);
  private fb                = inject(FormBuilder);
  private destroyRef        = inject(DestroyRef);

  protected workspace      = signal<WorkspaceDetailDto | null>(null);
  protected projects       = signal<ProjectDto[]>([]);
  protected loading        = signal(true);
  protected projectsLoading = signal(false);
  protected activeTab      = signal<'projects' | 'members' | 'settings'>('projects');
  protected isAdmin        = signal(false);
  protected savingSettings = signal(false);

  readonly settingsForm = this.fb.nonNullable.group({
    name:        ['', [Validators.required, Validators.minLength(2)]],
    description: [''],
  });

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('workspaceId')!;

    this.currentUserSvc.user$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(u => {
      this.isAdmin.set(u?.tenantRole === 'Owner' || u?.tenantRole === 'Admin');
    });

    this.workspacesService.loadOne(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ws => {
          this.workspace.set(ws);
          this.settingsForm.patchValue({ name: ws.name, description: ws.description ?? '' });
          this.loading.set(false);
          this.loadProjects(id);
        },
        error: () => { this.loading.set(false); this.router.navigate(['/workspaces']); },
      });
  }

  /** Üye ekleme/çıkarma sonrası workspace'i ve üyeleri yeniden yükler. */
  protected reloadWorkspace(): void {
    const id = this.route.snapshot.paramMap.get('workspaceId')!;
    this.workspacesService.loadOne(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(ws => this.workspace.set(ws));
  }

  private loadProjects(workspaceId: string): void {
    this.projectsLoading.set(true);
    const cached = this.projectsService.getByWorkspace(workspaceId);
    if (cached.length) { this.projects.set(cached); this.projectsLoading.set(false); }

    this.projectsService.loadByWorkspace(workspaceId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next:  list => { this.projects.set(list); this.projectsLoading.set(false); },
        error: ()   => this.projectsLoading.set(false),
      });
  }

  protected openCreateProject(): void {
    const wsId = this.workspace()?.id;
    this.dialog
      .open(CreateProjectDialogComponent, { width: '480px', data: { workspaceId: wsId } })
      .afterClosed()
      .subscribe(p => {
        if (p) this.projects.update(list => [...list, p]);
      });
  }

  protected saveSettings(): void {
    if (this.settingsForm.invalid) return;
    const id = this.workspace()?.id;
    if (!id) return;
    this.savingSettings.set(true);
    const val = this.settingsForm.getRawValue();
    this.workspacesService.update(id, { name: val.name, description: val.description || undefined })
      .pipe(finalize(() => this.savingSettings.set(false)))
      .subscribe({ next: ws => this.workspace.update(w => w ? { ...w, ...ws } : w) });
  }
}
