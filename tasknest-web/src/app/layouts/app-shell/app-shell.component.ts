import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TopBarComponent } from './top-bar.component';
import { SidebarComponent } from './sidebar.component';
import { WorkspacesService } from '../../features/workspaces/workspaces.service';

/**
 * Authenticated kullanıcının temel layout'u.
 * TopBar (fixed) + Sidebar (sticky) + ana içerik router-outlet.
 */
@Component({
  selector: 'tn-app-shell',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, TopBarComponent, SidebarComponent],
  template: `
    <tn-top-bar />
    <div class="app-body">
      <tn-sidebar
        [collapsed]="sidebarCollapsed()"
        (collapseToggle)="sidebarCollapsed.set(!sidebarCollapsed())"
      />
      <main class="app-main" id="main-content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    :host { display: block; }

    .app-body {
      display: flex;
      min-height: calc(100vh - var(--topbar-height));
    }

    .app-main {
      flex: 1;
      padding: var(--space-8);
      max-width: var(--container-xl);
      min-width: 0;
      overflow-x: hidden;
    }
  `],
})
export class AppShellComponent implements OnInit {
  private workspacesService = inject(WorkspacesService);
  private destroyRef        = inject(DestroyRef);

  protected sidebarCollapsed = signal(false);

  ngOnInit(): void {
    // Workspace listesi yoksa yükle (sayfa yenilenmesinde)
    if (!this.workspacesService.workspaces.length) {
      this.workspacesService.loadAll()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe();
    }
  }
}
