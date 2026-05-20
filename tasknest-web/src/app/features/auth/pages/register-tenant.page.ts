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

/** Türkçe karakterleri normalleştirir ve slug üretir. */
function toSlug(input: string): string {
  return input
    .toLowerCase()
    .replace(/ı/g, 'i').replace(/ş/g, 's').replace(/ğ/g, 'g')
    .replace(/ç/g, 'c').replace(/ö/g, 'o').replace(/ü/g, 'u')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 40);
}

@Component({
  selector: 'tn-register-tenant-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card">
      <div class="card-header">
        <h2 class="card-title">Hesap oluştur</h2>
      </div>

      <form [formGroup]="form" (ngSubmit)="onSubmit()">

        <div class="form-group">
          <label class="input-label" for="companyName">Şirket / Ekip adı</label>
          <input
            id="companyName"
            type="text"
            class="input"
            [class.has-error]="isInvalid('companyName')"
            formControlName="companyName"
            placeholder="Örn: Acme Yazılım"
          />
          @if (isInvalid('companyName')) {
            <p class="input-error">Şirket adı en az 2 karakter olmalıdır.</p>
          }
        </div>

        <div class="form-group">
          <label class="input-label" for="slug">
            URL tanımlayıcı
            <span class="input-helper" style="display:inline; margin-left:4px;">
              (otomatik oluşturuldu)
            </span>
          </label>
          <input
            id="slug"
            type="text"
            class="input"
            [class.has-error]="isInvalid('slug')"
            formControlName="slug"
            placeholder="acme-yazilim"
          />
          @if (isInvalid('slug')) {
            <p class="input-error">Tanımlayıcı yalnızca küçük harf, rakam ve tire içerebilir.</p>
          }
        </div>

        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px;">
          <div class="form-group">
            <label class="input-label" for="firstName">Ad</label>
            <input
              id="firstName"
              type="text"
              class="input"
              [class.has-error]="isInvalid('firstName')"
              formControlName="firstName"
              placeholder="Ada"
            />
            @if (isInvalid('firstName')) {
              <p class="input-error">Zorunlu.</p>
            }
          </div>
          <div class="form-group">
            <label class="input-label" for="lastName">Soyad</label>
            <input
              id="lastName"
              type="text"
              class="input"
              [class.has-error]="isInvalid('lastName')"
              formControlName="lastName"
              placeholder="Lovelace"
            />
            @if (isInvalid('lastName')) {
              <p class="input-error">Zorunlu.</p>
            }
          </div>
        </div>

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
            autocomplete="new-password"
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
          {{ loading() ? 'Oluşturuluyor...' : 'Hesap oluştur' }}
        </button>
      </form>

      <div class="divider-text">zaten hesabın var mı?</div>
      <div style="text-align: center; margin-top: 12px;">
        <a routerLink="/auth/login" class="link" style="font-size: 14px;">Giriş yap</a>
      </div>
    </div>
  `,
})
export class RegisterTenantPage {
  private readonly fb     = inject(FormBuilder);
  private readonly auth   = inject(AuthService);
  private readonly router = inject(Router);

  readonly loading     = signal(false);
  readonly serverError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    companyName: ['', [Validators.required, Validators.minLength(2)]],
    slug:        ['', [Validators.required, Validators.pattern(/^[a-z0-9-]+$/)]],
    firstName:   ['', [Validators.required, Validators.minLength(2)]],
    lastName:    ['', [Validators.required, Validators.minLength(2)]],
    email:       ['', [Validators.required, Validators.email]],
    password:    ['', [Validators.required, Validators.minLength(8)]],
  });

  constructor() {
    // companyName değiştikçe slug otomatik güncellenir
    this.form.controls.companyName.valueChanges.subscribe(name => {
      if (name) {
        this.form.controls.slug.setValue(toSlug(name), { emitEvent: false });
      }
    });
  }

  isInvalid(field: keyof typeof this.form.controls): boolean {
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
      .registerTenant(this.form.getRawValue())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next:  () => this.router.navigate(['/dashboard']),
        error: (err: any) => {
          if (err?.errors?.slug) {
            this.form.controls.slug.setErrors({ backend: err.errors.slug[0] });
          } else if (err?.errors?.email) {
            this.form.controls.email.setErrors({ backend: err.errors.email[0] });
          } else {
            this.serverError.set(err?.message ?? 'Kayıt oluşturulamadı. Tekrar deneyin.');
          }
        },
      });
  }
}
