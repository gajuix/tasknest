import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { LucidePlus, LucideUserMinus, LucideMail } from '@lucide/angular';
import { UsersService } from '../../users/users.service';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { ToastService } from '../../../shared/components/toast/toast.service';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { UserDto, InvitationDto } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-members-list-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink, FormsModule, AvatarComponent, TimeAgoPipe, PageHeaderComponent,
    LucidePlus, LucideUserMinus, LucideMail,
  ],
  template: `
    <tn-page-header title="Üyeler">
      <a routerLink="/members/invite" class="btn btn-primary btn-sm">
        <svg lucidePlus [size]="14" /> Davet Et
      </a>
    </tn-page-header>

    <!-- Tabs -->
    <div class="tab-nav">
      <button class="tab-btn" [class.active]="tab() === 'active'" (click)="tab.set('active')">
        Aktif Üyeler <span class="badge">{{ users().length }}</span>
      </button>
      <button class="tab-btn" [class.active]="tab() === 'pending'" (click)="loadInvitations(); tab.set('pending')">
        Bekleyen Davetler <span class="badge">{{ invitations().length }}</span>
      </button>
    </div>

    <!-- Active Members -->
    @if (tab() === 'active') {
      <!-- Arama -->
      <div style="margin-bottom:var(--space-4);max-width:320px;">
        <input class="input" type="text" placeholder="İsim veya e-posta ara..."
               [(ngModel)]="searchQuery" (input)="filterUsers()" />
      </div>

      @if (loading()) {
        @for (_ of [1,2,3,4,5]; track $index) {
          <div class="skeleton" style="height:56px;margin-bottom:4px;"></div>
        }
      } @else if (!filtered().length) {
        <p style="color:var(--text-tertiary);font-size:14px;padding:16px 0;">Üye bulunamadı.</p>
      } @else {
        <table class="table">
          <thead>
            <tr><th>Kullanıcı</th><th>Rol</th><th>Durum</th><th>Son Giriş</th><th></th></tr>
          </thead>
          <tbody>
            @for (u of filtered(); track u.id) {
              <tr>
                <td>
                  <div style="display:flex;align-items:center;gap:8px;">
                    <tn-avatar [user]="u" [size]="30" />
                    <div>
                      <div style="font-size:13px;font-weight:500;">{{ u.firstName }} {{ u.lastName }}</div>
                      <div style="font-size:12px;color:var(--text-tertiary);">{{ u.email }}</div>
                    </div>
                  </div>
                </td>
                <td>
                  <span class="badge" [class.badge-info]="u.tenantRole === 'Owner'">
                    {{ u.tenantRole === 'Owner' ? 'Sahibi' : u.tenantRole === 'Admin' ? 'Admin' : 'Üye' }}
                  </span>
                </td>
                <td>
                  <span class="badge" [class.badge-success]="u.isActive" [class.badge-warning]="!u.isActive">
                    {{ u.isActive ? 'Aktif' : 'Pasif' }}
                  </span>
                </td>
                <td style="font-size:12px;color:var(--text-tertiary);">
                  {{ u.lastLoginAt ? (u.lastLoginAt | timeAgo) : 'Hiç giriş yapmadı' }}
                </td>
                <td>
                  @if (currentUser()?.tenantRole === 'Owner' && u.id !== currentUser()?.id) {
                    <button class="btn btn-ghost btn-sm" style="color:var(--danger);"
                            (click)="removeMember(u)" aria-label="Çıkar">
                      <svg lucideUserMinus [size]="14" />
                    </button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      }
    }

    <!-- Pending Invitations -->
    @if (tab() === 'pending') {
      @if (!invitations().length) {
        <p style="color:var(--text-tertiary);font-size:14px;padding:16px 0;">Bekleyen davet yok.</p>
      } @else {
        <table class="table">
          <thead>
            <tr><th>E-posta</th><th>Rol</th><th>Gönderildi</th><th>Son tarih</th><th></th></tr>
          </thead>
          <tbody>
            @for (inv of invitations(); track inv.id) {
              <tr>
                <td style="font-size:13px;">{{ inv.email }}</td>
                <td><span class="badge">{{ inv.tenantRole }}</span></td>
                <td style="font-size:12px;color:var(--text-tertiary);">{{ inv.createdAt | timeAgo }}</td>
                <td style="font-size:12px;color:var(--text-tertiary);">{{ inv.expiresAt | timeAgo }}</td>
                <td>
                  <div style="display:flex;gap:4px;">
                    <button class="btn btn-ghost btn-sm" (click)="resend(inv)" title="Yeniden gönder">
                      <svg lucideMail [size]="13" />
                    </button>
                    <button class="btn btn-ghost btn-sm" style="color:var(--danger);"
                            (click)="cancelInvite(inv)" title="İptal et">
                      <svg lucideUserMinus [size]="13" />
                    </button>
                  </div>
                </td>
              </tr>
            }
          </tbody>
        </table>
      }
    }
  `,
  styles: [`
    .tab-nav { display:flex; border-bottom:1px solid var(--border-default); margin-bottom:var(--space-5); }
    .tab-btn {
      padding:var(--space-2) var(--space-4); font-size:14px; font-weight:500;
      color:var(--text-secondary); background:none; border:none;
      border-bottom:2px solid transparent; cursor:pointer; margin-bottom:-1px;
      display:flex; align-items:center; gap:6px; transition:color 120ms;
      &:hover { color:var(--text-primary); }
      &.active { color:var(--accent); border-bottom-color:var(--accent); }
    }
  `],
})
export class MembersListPage implements OnInit {
  private usersSvc     = inject(UsersService);
  private currentUserSvc = inject(CurrentUserService);
  private dialog       = inject(MatDialog);
  private toast        = inject(ToastService);
  private destroyRef   = inject(DestroyRef);

  protected tab         = signal<'active' | 'pending'>('active');
  protected users       = signal<UserDto[]>([]);
  protected filtered    = signal<UserDto[]>([]);
  protected invitations = signal<InvitationDto[]>([]);
  protected loading     = signal(true);
  protected currentUser = signal(this.currentUserSvc.currentUser);
  protected searchQuery = '';

  ngOnInit(): void {
    this.currentUserSvc.user$.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(u => this.currentUser.set(u));

    this.usersSvc.loadAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: list => { this.users.set(list); this.filtered.set(list); this.loading.set(false); },
        error: () => this.loading.set(false),
      });
  }

  protected filterUsers(): void {
    const q = this.searchQuery.toLowerCase();
    this.filtered.set(!q ? this.users() : this.users().filter(u =>
      u.firstName.toLowerCase().includes(q) || u.lastName.toLowerCase().includes(q) || u.email.toLowerCase().includes(q)
    ));
  }

  protected loadInvitations(): void {
    this.usersSvc.getInvitations()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(list => this.invitations.set(list));
  }

  protected removeMember(user: UserDto): void {
    this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Üyeyi çıkar', message: `${user.firstName} ${user.lastName} tenant'tan çıkarılsın mı?`, confirmText: 'Çıkar', danger: true },
    }).afterClosed().subscribe(ok => {
      if (!ok) return;
      this.usersSvc.delete(user.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: () => {
          this.users.update(list => list.filter(u => u.id !== user.id));
          this.filtered.update(list => list.filter(u => u.id !== user.id));
          this.toast.success('Üye çıkarıldı.');
        },
        error: err => this.toast.error(err?.message ?? 'Çıkarılamadı.'),
      });
    });
  }

  protected resend(inv: InvitationDto): void {
    this.usersSvc.resendInvitation(inv.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.toast.success('Davet yeniden gönderildi.'), error: () => this.toast.error('Gönderilemedi.') });
  }

  protected cancelInvite(inv: InvitationDto): void {
    this.usersSvc.cancelInvitation(inv.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.invitations.update(list => list.filter(i => i.id !== inv.id)) });
  }
}
