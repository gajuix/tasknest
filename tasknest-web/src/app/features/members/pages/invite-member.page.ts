import {
  ChangeDetectionStrategy, Component, inject, signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { LucideCopy, LucideCheck } from '@lucide/angular';
import { UsersService } from '../../users/users.service';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'tn-invite-member-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, RouterLink, PageHeaderComponent, LucideCopy, LucideCheck],
  template: `
    <tn-page-header title="Yeni Üye Davet Et" />

    @if (!inviteResult()) {
      <div style="max-width:480px;">
        <form [formGroup]="form" (ngSubmit)="onSubmit()">
          <div class="form-group">
            <label class="input-label" for="inv-email">E-posta *</label>
            <input id="inv-email" type="email" class="input"
                   [class.has-error]="isInvalid('email')"
                   formControlName="email" placeholder="ornek@sirket.com" />
            @if (isInvalid('email')) { <p class="input-error">Geçerli e-posta giriniz.</p> }
          </div>

          <div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;">
            <div class="form-group">
              <label class="input-label" for="inv-fn">Ad</label>
              <input id="inv-fn" type="text" class="input" formControlName="firstName" placeholder="Ada" />
            </div>
            <div class="form-group">
              <label class="input-label" for="inv-ln">Soyad</label>
              <input id="inv-ln" type="text" class="input" formControlName="lastName" placeholder="Lovelace" />
            </div>
          </div>

          <div class="form-group">
            <label class="input-label" for="inv-role">Rol</label>
            <select id="inv-role" class="input" formControlName="tenantRole">
              <option value="Admin">Admin</option>
              <option value="Member">Üye</option>
            </select>
          </div>

          @if (serverError()) {
            <p class="input-error" style="margin-bottom:12px;">{{ serverError() }}</p>
          }

          <div style="display:flex;gap:8px;">
            <button type="submit" class="btn btn-primary btn-sm" [disabled]="loading()">
              {{ loading() ? 'Gönderiliyor...' : 'Davet gönder' }}
            </button>
            <a routerLink="/members" class="btn btn-secondary btn-sm">İptal</a>
          </div>
        </form>
      </div>
    } @else {
      <!-- Başarı ekranı -->
      <div style="max-width:520px;">
        <div style="display:flex;align-items:center;gap:8px;margin-bottom:20px;">
          <div style="width:32px;height:32px;border-radius:50%;background:var(--success-subtle);display:flex;align-items:center;justify-content:center;flex-shrink:0;">
            <svg lucideCheck [size]="16" style="color:var(--success);" />
          </div>
          <div>
            <p style="font-size:15px;font-weight:600;margin:0;">Davet oluşturuldu</p>
            <p style="font-size:13px;color:var(--text-secondary);margin:0;">{{ inviteResult()!.email }} adresine gönderildi.</p>
          </div>
        </div>

        <div class="card" style="margin-bottom:20px;">
          <p style="font-size:13px;color:var(--text-secondary);margin:0 0 8px;">Aşağıdaki bağlantıyı kullanıcıyla paylaşın:</p>
          <div style="display:flex;gap:8px;align-items:center;">
            <input class="input" readonly [value]="inviteUrl()" style="font-size:12px;font-family:var(--font-mono);" />
            <button class="btn btn-secondary btn-sm" style="flex-shrink:0;" (click)="copyLink()">
              @if (copied()) {
                <svg lucideCheck [size]="14" style="color:var(--success);" />
              } @else {
                <svg lucideCopy [size]="14" />
              }
            </button>
          </div>
        </div>

        <div style="display:flex;gap:8px;">
          <button class="btn btn-primary btn-sm" (click)="reset()">Başka birini davet et</button>
          <a routerLink="/members" class="btn btn-secondary btn-sm">Üyeler listesine dön</a>
        </div>
      </div>
    }
  `,
})
export class InviteMemberPage {
  private fb       = inject(FormBuilder);
  private usersSvc = inject(UsersService);

  protected loading     = signal(false);
  protected serverError = signal<string | null>(null);
  protected inviteResult = signal<{ email: string; rawToken: string } | null>(null);
  protected copied      = signal(false);

  readonly form = this.fb.nonNullable.group({
    email:      ['', [Validators.required, Validators.email]],
    firstName:  [''],
    lastName:   [''],
    tenantRole: ['Member'],
  });

  isInvalid(f: keyof typeof this.form.controls): boolean {
    return this.form.controls[f].invalid && this.form.controls[f].touched;
  }

  protected inviteUrl(): string {
    const token = this.inviteResult()?.rawToken ?? '';
    return `${environment.apiBaseUrl.replace(':5001', ':4200')}/auth/accept-invitation/${token}`;
  }

  protected onSubmit(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.loading.set(true);
    this.serverError.set(null);
    const val = this.form.getRawValue();
    this.usersSvc.invite({
      email: val.email,
      firstName: val.firstName || val.email.split('@')[0],
      lastName:  val.lastName || '',
      tenantRole: val.tenantRole as any,
    }).pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: r => this.inviteResult.set({ email: r.email, rawToken: r.rawToken }),
        error: err => this.serverError.set(err?.message ?? 'Davet gönderilemedi.'),
      });
  }

  protected copyLink(): void {
    navigator.clipboard.writeText(this.inviteUrl()).then(() => {
      this.copied.set(true);
      setTimeout(() => this.copied.set(false), 2000);
    });
  }

  protected reset(): void {
    this.inviteResult.set(null);
    this.form.reset({ tenantRole: 'Member' });
  }
}
