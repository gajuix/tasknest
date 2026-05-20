import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { ApiError } from '../../../shared/types/api-types';

@Component({
  selector: 'tn-login-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card">
      <div class="card-header">
        <h2 class="card-title">Hesabına giriş yap</h2>
      </div>

      <form [formGroup]="form" (ngSubmit)="onSubmit()">
        <div class="form-group">
          <label class="input-label" for="email">E-posta</label>
          <input
            id="email"
            type="email"
            class="input"
            [class.has-error]="isInvalid('email')"
            formControlName="email"
            autocomplete="email"
            placeholder="ornek@sirket.com"
          />
          @if (isInvalid('email')) {
            <p class="input-error">Geçerli bir e-posta giriniz.</p>
          }
        </div>

        <div class="form-group">
          <label class="input-label" for="password">Parola</label>
          <input
            id="password"
            type="password"
            class="input"
            [class.has-error]="isInvalid('password')"
            formControlName="password"
            autocomplete="current-password"
            placeholder="En az 8 karakter"
          />
          @if (isInvalid('password')) {
            <p class="input-error">Parola en az 8 karakter olmalıdır.</p>
          }
        </div>

        @if (serverError()) {
          <p class="input-error" style="margin-bottom: 12px;">{{ serverError() }}</p>
        }

        <button
          type="submit"
          class="btn btn-primary"
          style="width: 100%; justify-content: center; margin-bottom: 16px;"
          [disabled]="loading()"
        >
          {{ loading() ? 'Giriş yapılıyor...' : 'Giriş yap' }}
        </button>
      </form>

      <div class="divider-text">veya</div>

      <div style="text-align: center; margin-top: 12px;">
        <a routerLink="/auth/register" class="link" style="font-size: 14px;">
          Yeni hesap oluştur
        </a>
      </div>
    </div>
  `,
})
export class LoginPage {
  private readonly fb     = inject(FormBuilder);
  private readonly auth   = inject(AuthService);
  private readonly router = inject(Router);

  readonly loading     = signal(false);
  readonly serverError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email:    ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  isInvalid(field: 'email' | 'password'): boolean {
    const ctrl = this.form.controls[field];
    return ctrl.invalid && ctrl.touched;
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.serverError.set(null);

    this.auth
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next:  () => this.router.navigate(['/dashboard']),
        error: (err: ApiError) => {
          if (err?.errorCode === 'INVALID_CREDENTIALS') {
            this.serverError.set('E-posta veya parola hatalı.');
          } else {
            this.serverError.set('Giriş yapılamadı. Lütfen tekrar deneyin.');
          }
        },
      });
  }
}
