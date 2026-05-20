import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { InvitationDetails } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-accept-invitation-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (loading()) {
      <div class="card" style="text-align: center; padding: 32px;">
        <p style="color: var(--text-secondary);">Davet bilgileri yükleniyor...</p>
      </div>
    } @else if (invalidToken()) {
      <div class="card" style="text-align: center;">
        <p style="color: var(--danger); margin-bottom: 16px;">
          Bu davet geçersiz veya süresi dolmuş.
        </p>
        <a routerLink="/auth/login" class="btn btn-secondary" style="display: inline-flex;">
          Giriş sayfasına dön
        </a>
      </div>
    } @else if (invitation()) {
      <div class="card">
        <div class="card-header">
          <h2 class="card-title">Daveti kabul et</h2>
        </div>
        <p style="color: var(--text-secondary); margin-bottom: 20px; font-size: 14px;">
          <strong>{{ invitation()!.tenantCompanyName }}</strong> sizi davet etti.
        </p>

        <form [formGroup]="form" (ngSubmit)="onSubmit()">
          <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px;">
            <div class="form-group">
              <label class="input-label" for="firstName">Ad</label>
              <input id="firstName" type="text" class="input" formControlName="firstName" />
            </div>
            <div class="form-group">
              <label class="input-label" for="lastName">Soyad</label>
              <input id="lastName" type="text" class="input" formControlName="lastName" />
            </div>
          </div>

          <div class="form-group">
            <label class="input-label" for="email">E-posta</label>
            <input id="email" type="email" class="input" formControlName="email" [attr.readonly]="true" />
          </div>

          <div class="form-group">
            <label class="input-label" for="password">Parola</label>
            <input
              id="password"
              type="password"
              class="input"
              [class.has-error]="isPasswordInvalid()"
              formControlName="password"
              autocomplete="new-password"
              placeholder="En az 8 karakter"
            />
            @if (isPasswordInvalid()) {
              <p class="input-error">Parola en az 8 karakter olmalıdır.</p>
            }
          </div>

          @if (serverError()) {
            <p class="input-error" style="margin-bottom: 12px;">{{ serverError() }}</p>
          }

          <button
            type="submit"
            class="btn btn-primary"
            style="width: 100%; justify-content: center;"
            [disabled]="submitting()"
          >
            {{ submitting() ? 'Kaydediliyor...' : 'Hesabı aktifleştir' }}
          </button>
        </form>
      </div>
    }
  `,
})
export class AcceptInvitationPage implements OnInit {
  private readonly fb     = inject(FormBuilder);
  private readonly auth   = inject(AuthService);
  private readonly route  = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly loading     = signal(true);
  readonly submitting  = signal(false);
  readonly invalidToken = signal(false);
  readonly serverError = signal<string | null>(null);
  readonly invitation  = signal<InvitationDetails | null>(null);

  private token = '';

  readonly form = this.fb.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(2)]],
    lastName:  ['', [Validators.required, Validators.minLength(2)]],
    email:     [{ value: '', disabled: true }, []],
    password:  ['', [Validators.required, Validators.minLength(8)]],
  });

  ngOnInit(): void {
    this.token = this.route.snapshot.params['token'] ?? '';

    this.auth.getInvitationDetails(this.token)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: details => {
          this.invitation.set(details);
          this.form.patchValue({
            firstName: details.firstName,
            lastName:  details.lastName,
            email:     details.email,
          });
        },
        error: () => this.invalidToken.set(true),
      });
  }

  isPasswordInvalid(): boolean {
    const ctrl = this.form.controls.password;
    return ctrl.invalid && ctrl.touched;
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.serverError.set(null);

    const raw = this.form.getRawValue();
    this.auth
      .acceptInvitation({ token: this.token, ...raw })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next:  () => this.router.navigate(['/dashboard']),
        error: (err: any) =>
          this.serverError.set(err?.message ?? 'Hesap aktifleştirilemedi.'),
      });
  }
}
