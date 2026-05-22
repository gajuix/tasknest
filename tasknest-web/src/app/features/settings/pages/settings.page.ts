import {
  ChangeDetectionStrategy, Component, DestroyRef,
  OnInit, inject, signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { CurrentUserService } from '../../../core/current-user/current-user.service';
import { UsersService } from '../../users/users.service';
import { ToastService } from '../../../shared/components/toast/toast.service';
import { AvatarComponent } from '../../../shared/components/avatar/avatar.component';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';

@Component({
  selector: 'tn-settings-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, AvatarComponent, PageHeaderComponent],
  template: `
    <tn-page-header title="Ayarlar" />

    <!-- Tabs -->
    <div class="tab-nav">
      <button class="tab-btn" [class.active]="tab() === 'profile'" (click)="tab.set('profile')">Profil</button>
      @if (isOwner()) {
        <button class="tab-btn" [class.active]="tab() === 'tenant'" (click)="tab.set('tenant')">Tenant</button>
      }
    </div>

    <!-- Profile Tab -->
    @if (tab() === 'profile') {
      <div style="max-width:480px;">
        <!-- Avatar -->
        <div style="display:flex;align-items:center;gap:var(--space-4);margin-bottom:var(--space-6);">
          <tn-avatar [user]="currentUser()" [size]="56" />
          <div>
            <p style="font-size:13px;font-weight:500;margin:0;">{{ currentUser()?.email }}</p>
            <p style="font-size:12px;color:var(--text-tertiary);margin:4px 0 0;">
              Avatar: Gravatar ({{ currentUser()?.email }})
            </p>
          </div>
        </div>

        <form [formGroup]="profileForm" (ngSubmit)="saveProfile()">
          <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;">
            <div class="form-group">
              <label class="input-label" for="set-fn">Ad</label>
              <input id="set-fn" type="text" class="input"
                     [class.has-error]="isInvalid(profileForm, 'firstName')"
                     formControlName="firstName" />
            </div>
            <div class="form-group">
              <label class="input-label" for="set-ln">Soyad</label>
              <input id="set-ln" type="text" class="input"
                     [class.has-error]="isInvalid(profileForm, 'lastName')"
                     formControlName="lastName" />
            </div>
          </div>

          <div class="form-group">
            <label class="input-label">E-posta</label>
            <input type="email" class="input" [value]="currentUser()?.email ?? ''" readonly
                   style="background:var(--bg-muted);cursor:not-allowed;" />
            <p class="input-helper">E-posta değiştirilemez.</p>
          </div>

          <button type="submit" class="btn btn-primary btn-sm" [disabled]="savingProfile()">
            {{ savingProfile() ? 'Kaydediliyor...' : 'Kaydet' }}
          </button>
        </form>
      </div>
    }

    <!-- Tenant Tab -->
    @if (tab() === 'tenant' && isOwner()) {
      <div style="max-width:480px;">
        <div class="form-group">
          <label class="input-label">Şirket / Tenant Adı</label>
          <input type="text" class="input"
                 [value]="currentUser()?.tenantCompanyName ?? ''" readonly
                 style="background:var(--bg-muted);cursor:not-allowed;" />
        </div>
        <div class="form-group">
          <label class="input-label">Slug (URL tanımlayıcı)</label>
          <input type="text" class="input"
                 [value]="currentUser()?.tenantSlug ?? ''" readonly
                 style="background:var(--bg-muted);cursor:not-allowed;" />
          <p class="input-helper">Slug değiştirilemez.</p>
        </div>

        <hr class="divider" style="margin:var(--space-8) 0;" />

        <div>
          <p style="font-size:14px;font-weight:600;color:var(--danger);margin-bottom:8px;">Tehlikeli Bölge</p>
          <button class="btn btn-danger btn-sm" disabled title="Phase 6'da aktif edilecek">
            Hesabı Sil (Phase 6)
          </button>
        </div>
      </div>
    }
  `,
  styles: [`
    .tab-nav { display:flex; border-bottom:1px solid var(--border-default); margin-bottom:var(--space-6); }
    .tab-btn {
      padding:var(--space-2) var(--space-4); font-size:14px; font-weight:500;
      color:var(--text-secondary); background:none; border:none;
      border-bottom:2px solid transparent; cursor:pointer; margin-bottom:-1px;
      &:hover { color:var(--text-primary); }
      &.active { color:var(--accent); border-bottom-color:var(--accent); }
    }
  `],
})
export class SettingsPage implements OnInit {
  private currentUserSvc = inject(CurrentUserService);
  private usersSvc       = inject(UsersService);
  private toast          = inject(ToastService);
  private fb             = inject(FormBuilder);
  private destroyRef     = inject(DestroyRef);

  protected tab          = signal<'profile' | 'tenant'>('profile');
  protected currentUser  = signal(this.currentUserSvc.currentUser);
  protected savingProfile = signal(false);
  protected isOwner      = signal(false);

  readonly profileForm = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName:  ['', [Validators.required, Validators.minLength(2)]],
  });

  ngOnInit(): void {
    this.currentUserSvc.user$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(u => {
      this.currentUser.set(u);
      this.isOwner.set(u?.tenantRole === 'Owner');
      if (u) this.profileForm.patchValue({ firstName: u.firstName, lastName: u.lastName });
    });
  }

  isInvalid(form: typeof this.profileForm, field: keyof typeof this.profileForm.controls): boolean {
    return form.controls[field].invalid && form.controls[field].touched;
  }

  protected saveProfile(): void {
    if (this.profileForm.invalid) { this.profileForm.markAllAsTouched(); return; }
    const id = this.currentUser()?.id;
    if (!id) return;
    this.savingProfile.set(true);
    const val = this.profileForm.getRawValue();
    this.usersSvc.update(id, val)
      .pipe(finalize(() => this.savingProfile.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updated => {
          this.currentUserSvc.setUser({ ...this.currentUser()!, firstName: updated.firstName, lastName: updated.lastName });
          this.toast.success('Profil güncellendi.');
        },
        error: err => this.toast.error(err?.message ?? 'Güncellenemedi.'),
      });
  }
}
