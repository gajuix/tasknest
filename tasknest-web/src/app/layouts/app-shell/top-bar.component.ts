import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import {
  LucideBell, LucideChevronDown, LucideCheck,
  LucideUser, LucideSettings, LucideLogOut, LucidePlus,
} from '@lucide/angular';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { CurrentUserService } from '../../core/current-user/current-user.service';
import { WorkspacesService } from '../../features/workspaces/workspaces.service';
import { AvatarComponent } from '../../shared/components/avatar/avatar.component';
import { ClickOutsideDirective } from '../../shared/directives/click-outside.directive';
import { WorkspaceDto } from '../../shared/types/api-types';

@Component({
  selector: 'tn-top-bar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, AvatarComponent, ClickOutsideDirective,
    LucideBell, LucideChevronDown, LucideCheck,
    LucideUser, LucideSettings, LucideLogOut, LucidePlus,
  ],
  template: `
    <header class="topbar">
      <!-- Logo -->
      <a routerLink="/dashboard" class="topbar-brand">TaskNest</a>

      <!-- Workspace Selector -->
      <div class="ws-selector-wrap" tnClickOutside (clickOutside)="wsSelectorOpen.set(false)">
        <button class="ws-selector-btn" (click)="wsSelectorOpen.set(!wsSelectorOpen())">
          @if (currentWs()) {
            <span class="ws-dot" [style.background]="currentWs()!.color || '#94A3B8'"></span>
            <span class="truncate">{{ currentWs()!.name }}</span>
          } @else {
            <span style="color: var(--text-tertiary)">Çalışma alanı seç</span>
          }
          <svg lucideChevronDown [size]="14" />
        </button>

        @if (wsSelectorOpen()) {
          <div class="ws-dropdown">
            <ul class="ws-dropdown-list">
              @for (ws of workspaces(); track ws.id) {
                <li>
                  <button class="ws-dropdown-item" (click)="selectWorkspace(ws)">
                    <span class="ws-dot" [style.background]="ws.color || '#94A3B8'"></span>
                    <span class="truncate">{{ ws.name }}</span>
                    <span class="ws-meta">{{ ws.memberCount }} üye</span>
                    @if (ws.id === currentWs()?.id) {
                      <svg lucideCheck [size]="14" style="color: var(--accent); flex-shrink: 0;" />
                    }
                  </button>
                </li>
              }
            </ul>
            <div class="ws-dropdown-footer">
              <a routerLink="/workspaces" class="ws-new-btn"
                 (click)="wsSelectorOpen.set(false)">
                <svg lucidePlus [size]="14" />
                Yeni çalışma alanı
              </a>
            </div>
          </div>
        }
      </div>

      <!-- Sağ alan -->
      <div class="topbar-right">
        <!-- Notification bell (placeholder count DUR 16'da gerçek sayıyla) -->
        <a routerLink="/notifications" class="icon-btn" aria-label="Bildirimler">
          <svg lucideBell [size]="18" />
          <span class="notif-badge">3</span>
        </a>

        <!-- Avatar + dropdown -->
        <div class="avatar-wrap" tnClickOutside (clickOutside)="avatarMenuOpen.set(false)">
          <button class="avatar-btn" (click)="avatarMenuOpen.set(!avatarMenuOpen())"
                  aria-label="Kullanıcı menüsü">
            <tn-avatar [user]="currentUser()" [size]="30" />
          </button>

          @if (avatarMenuOpen()) {
            <div class="avatar-menu">
              @if (currentUser()) {
                <div class="avatar-menu-header">
                  <p class="avatar-menu-name">{{ currentUser()!.firstName }} {{ currentUser()!.lastName }}</p>
                  <p class="avatar-menu-email">{{ currentUser()!.email }}</p>
                </div>
                <div class="avatar-menu-separator"></div>
              }
              <a routerLink="/settings" class="avatar-menu-item"
                 (click)="avatarMenuOpen.set(false)">
                <svg lucideUser [size]="14" />
                Profil
              </a>
              <a routerLink="/settings" class="avatar-menu-item"
                 (click)="avatarMenuOpen.set(false)">
                <svg lucideSettings [size]="14" />
                Ayarlar
              </a>
              <div class="avatar-menu-separator"></div>
              <button class="avatar-menu-item danger" (click)="logout()"
                      [disabled]="loggingOut()">
                <svg lucideLogOut [size]="14" />
                {{ loggingOut() ? 'Çıkılıyor...' : 'Çıkış yap' }}
              </button>
            </div>
          }
        </div>
      </div>
    </header>
  `,
  styles: [`
    .topbar {
      height: var(--topbar-height);
      display: flex;
      align-items: center;
      gap: var(--space-3);
      padding: 0 var(--space-6);
      border-bottom: 1px solid var(--border-default);
      background: var(--bg-page);
      position: sticky;
      top: 0;
      z-index: var(--z-sticky);
    }

    .topbar-brand {
      font-size: 16px;
      font-weight: 600;
      color: var(--text-primary);
      text-decoration: none;
      flex-shrink: 0;
      letter-spacing: -0.01em;
    }

    /* Workspace Selector */
    .ws-selector-wrap { position: relative; }

    .ws-selector-btn {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 6px var(--space-3);
      border-radius: var(--radius-md);
      border: 1px solid var(--border-default);
      background: var(--bg-card);
      color: var(--text-primary);
      font-size: 13px;
      font-weight: 500;
      cursor: pointer;
      max-width: 200px;
      transition: border-color 120ms;
      &:hover { border-color: var(--border-strong); }
    }

    .ws-dot {
      width: 8px; height: 8px;
      border-radius: 50%;
      flex-shrink: 0;
    }

    .ws-dropdown {
      position: absolute;
      top: calc(100% + 4px);
      left: 0;
      min-width: 220px;
      background: var(--bg-card);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-md);
      z-index: var(--z-dropdown);
      overflow: hidden;
    }

    .ws-dropdown-list { list-style: none; padding: var(--space-1) 0; margin: 0; }

    .ws-dropdown-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      width: 100%;
      padding: 8px var(--space-3);
      font-size: 13px;
      color: var(--text-primary);
      background: none;
      border: none;
      cursor: pointer;
      text-align: left;
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
    }

    .ws-meta { margin-left: auto; font-size: 11px; color: var(--text-tertiary); }

    .ws-dropdown-footer {
      border-top: 1px solid var(--border-default);
      padding: var(--space-1) 0;
    }

    .ws-new-btn {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 8px var(--space-3);
      font-size: 13px;
      font-weight: 500;
      color: var(--accent);
      text-decoration: none;
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
    }

    /* Right section */
    .topbar-right {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      margin-left: auto;
    }

    .icon-btn {
      position: relative;
      display: flex;
      align-items: center;
      justify-content: center;
      width: 34px;
      height: 34px;
      border-radius: var(--radius-md);
      color: var(--text-secondary);
      text-decoration: none;
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); color: var(--text-primary); }
    }

    .notif-badge {
      position: absolute;
      top: 3px; right: 3px;
      min-width: 16px; height: 16px;
      padding: 0 4px;
      border-radius: var(--radius-full);
      background: var(--danger);
      color: white;
      font-size: 10px;
      font-weight: 600;
      display: flex;
      align-items: center;
      justify-content: center;
    }

    /* Avatar */
    .avatar-wrap { position: relative; }

    .avatar-btn {
      border: none;
      background: none;
      cursor: pointer;
      border-radius: 50%;
      padding: 0;
      display: flex;
    }

    .avatar-menu {
      position: absolute;
      top: calc(100% + 4px);
      right: 0;
      min-width: 200px;
      background: var(--bg-card);
      border: 1px solid var(--border-default);
      border-radius: var(--radius-md);
      box-shadow: var(--shadow-md);
      z-index: var(--z-dropdown);
      overflow: hidden;
    }

    .avatar-menu-header {
      padding: var(--space-3) var(--space-3) var(--space-2);
    }

    .avatar-menu-name {
      font-size: 13px;
      font-weight: 600;
      color: var(--text-primary);
      margin: 0 0 2px;
    }

    .avatar-menu-email {
      font-size: 12px;
      color: var(--text-tertiary);
      margin: 0;
    }

    .avatar-menu-separator {
      height: 1px;
      background: var(--border-default);
      margin: 2px 0;
    }

    .avatar-menu-item {
      display: flex;
      align-items: center;
      gap: var(--space-2);
      padding: 8px var(--space-3);
      font-size: 13px;
      color: var(--text-primary);
      text-decoration: none;
      background: none;
      border: none;
      cursor: pointer;
      width: 100%;
      text-align: left;
      transition: background 120ms;
      &:hover { background: var(--bg-subtle); }
      &.danger { color: var(--danger); }
      &.danger:hover { background: var(--danger-subtle); }
      &:disabled { opacity: 0.5; cursor: not-allowed; }
    }

    .truncate { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; flex: 1; min-width: 0; }
  `],
})
export class TopBarComponent implements OnInit {
  private authService    = inject(AuthService);
  private currentUserSvc = inject(CurrentUserService);
  private workspacesSvc  = inject(WorkspacesService);
  private router         = inject(Router);
  private destroyRef     = inject(DestroyRef);

  protected currentUser     = signal<import('../../shared/types/api-types').UserInfo | null>(null);
  protected workspaces      = signal<WorkspaceDto[]>([]);
  protected currentWs       = signal<WorkspaceDto | null>(null);
  protected wsSelectorOpen  = signal(false);
  protected avatarMenuOpen  = signal(false);
  protected loggingOut      = signal(false);

  ngOnInit(): void {
    this.currentUserSvc.user$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(u => this.currentUser.set(u));

    this.workspacesSvc.workspaces$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.workspaces.set(list));

    this.workspacesSvc.currentWorkspaceId$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(id => {
        this.currentWs.set(
          id ? this.workspacesSvc.workspaces.find(w => w.id === id) ?? null : null
        );
      });
  }

  protected selectWorkspace(ws: WorkspaceDto): void {
    this.workspacesSvc.setCurrent(ws.id);
    this.wsSelectorOpen.set(false);
  }

  protected logout(): void {
    this.loggingOut.set(true);
    this.authService.logout()
      .pipe(finalize(() => this.loggingOut.set(false)))
      .subscribe({
        next:  () => this.router.navigate(['/auth/login']),
        error: () => this.router.navigate(['/auth/login']),
      });
  }
}
