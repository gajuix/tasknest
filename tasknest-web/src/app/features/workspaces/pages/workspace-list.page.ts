import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { LucidePlus, LucideLayers } from '@lucide/angular';
import { WorkspacesService } from '../workspaces.service';
import { CreateWorkspaceDialogComponent } from '../components/create-workspace-dialog.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';
import { WorkspaceDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-workspace-list-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, PageHeaderComponent, EmptyStateComponent, LucidePlus, LucideLayers],
  template: `
    <tn-page-header title="Çalışma Alanları">
      <button class="btn btn-primary btn-sm" (click)="openCreateDialog()">
        <svg lucidePlus [size]="16" /> Yeni çalışma alanı
      </button>
    </tn-page-header>

    @if (loading()) {
      <div class="ws-grid">
        @for (_ of [1,2,3,4,5,6]; track $index) {
          <div class="skeleton" style="height: 120px;"></div>
        }
      </div>
    } @else if (!workspaces().length) {
      <tn-empty-state
        title="Henüz çalışma alanı oluşturmadın"
        description="Ekibini organize etmek için bir çalışma alanı oluştur."
      >
        <div slot="icon">
          <svg lucideLayers [size]="40" />
        </div>
        <button class="btn btn-primary btn-sm" (click)="openCreateDialog()">
          <svg lucidePlus [size]="16" /> Oluştur
        </button>
      </tn-empty-state>
    } @else {
      <div class="ws-grid">
        @for (ws of workspaces(); track ws.id) {
          <div class="ws-card" [routerLink]="['/workspaces', ws.id]"
               role="button" tabindex="0">
            <div class="ws-card-header">
              <span class="ws-color-dot" [style.background]="ws.color || '#94A3B8'"></span>
              <h3 class="ws-card-name">{{ ws.name }}</h3>
            </div>
            @if (ws.description) {
              <p class="ws-card-desc">{{ ws.description }}</p>
            }
            <div class="ws-card-footer">
              <span class="badge">{{ ws.projectCount }} proje</span>
              <span class="badge">{{ ws.memberCount }} üye</span>
            </div>
          </div>
        }
      </div>
    }
  `,
  styles: [`
    .ws-grid {
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: var(--space-4);
    }

    @media (max-width: 1024px) {
      .ws-grid { grid-template-columns: repeat(2, 1fr); }
    }

    .ws-card {
      padding: var(--space-5);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      cursor: pointer;
      transition: background 120ms;
      display: flex;
      flex-direction: column;
      gap: var(--space-3);

      &:hover { background: var(--bg-subtle); }
    }

    .ws-card-header {
      display: flex;
      align-items: center;
      gap: var(--space-2);
    }

    .ws-color-dot {
      width: 12px; height: 12px;
      border-radius: 50%;
      flex-shrink: 0;
    }

    .ws-card-name {
      font-size: var(--text-base);
      font-weight: 600;
      color: var(--text-primary);
      margin: 0;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .ws-card-desc {
      font-size: var(--text-sm);
      color: var(--text-secondary);
      margin: 0;
      overflow: hidden;
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
    }

    .ws-card-footer {
      display: flex;
      gap: var(--space-2);
      margin-top: auto;
    }
  `],
})
export class WorkspaceListPage implements OnInit {
  private workspacesService = inject(WorkspacesService);
  private dialog            = inject(MatDialog);
  private router            = inject(Router);
  private destroyRef        = inject(DestroyRef);

  protected workspaces = signal<WorkspaceDto[]>([]);
  protected loading    = signal(true);

  ngOnInit(): void {
    this.workspacesService.workspaces$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => { this.workspaces.set(list); this.loading.set(false); });

    this.workspacesService.loadAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ error: () => this.loading.set(false) });
  }

  protected openCreateDialog(): void {
    this.dialog
      .open(CreateWorkspaceDialogComponent, { width: '480px', disableClose: false })
      .afterClosed()
      .subscribe(ws => { if (ws) this.router.navigate(['/workspaces', ws.id]); });
  }
}
