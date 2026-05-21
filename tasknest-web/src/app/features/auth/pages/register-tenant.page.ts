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
            <span class="input-helper" style="display:inline; margin-left:4px;">(otomatik)</span>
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
            <p class="input-error">Yalnızca küçük harf, rakam ve tire içerebilir.</p>
          }
        </div>

        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 12px;">
          <div class="form-group">
            <label class="input-label" for="ownerFirstName">Ad</label>
            <input
              id="ownerFirstName"
              type="text"
              class="input"
              [class.has-error]="isInvalid('ownerFirstName')"
              formControlName="ownerFirstName"
              placeholder="Ada"
            />
            @if (isInvalid('ownerFirstName')) {
              <p class="input-error">Zorunlu.</p>
            }
          </div>
          <div class="form-group">
            <label class="input-label" for="ownerLastName">Soyad</label>
            <input
              id="ownerLastName"
              type="text"
              class="input"
              [class.has-error]="isInvalid('ownerLastName')"
              formControlName="ownerLastName"
              placeholder="Lovelace"
            />
            @if (isInvalid('ownerLastName')) {
              <p class="input-error">Zorunlu.</p>
            }
          </div>
        </div>

        <div class="form-group">
          <label class="input-label" for="ownerEmail">E-posta</label>
          <input
            id="ownerEmail"
            type="email"
            class="input"
            [class.has-error]="isInvalid('ownerEmail')"
            formControlName="ownerEmail"
            autocomplete="email"
            placeholder="ornek@sirket.com"
          />
          @if (isInvalid('ownerEmail')) {
            <p class="input-error">Geçerli bir e-posta giriniz.</p>
          }
        </div>

        <div class="form-group">
          <label class="input-label" for="ownerPassword">Parola</label>
          <input
            id="ownerPassword"
            type="password"
            class="input"
            [class.has-error]="isInvalid('ownerPassword')"
            formControlName="ownerPassword"
            autocomplete="new-password"
            placeholder="En az 8 karakter, büyük/küçük harf + rakam"
          />
          @if (isInvalid('ownerPassword')) {
            <p class="input-error">En az 8 karakter, büyük/küçük harf ve rakam içermelidir.</p>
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
    companyName:    ['', [Validators.required, Validators.minLength(2)]],
    slug:           ['', [Validators.required, Validators.pattern(/^[a-z0-9-]+$/)]],
    ownerFirstName: ['', [Validators.required, Validators.minLength(2)]],
    ownerLastName:  ['', [Validators.required, Validators.minLength(2)]],
    ownerEmail:     ['', [Validators.required, Validators.email]],
    ownerPassword:  ['', [Validators.required, Validators.minLength(8)]],
  });

  constructor() {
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
        next: () => this.router.navigate(['/dashboard']),
        error: (err: any) => {
          // Backend validation hatalarını form alanlarına yansıt
          if (err?.errors) {
            const errors = err.errors as Record<string, string[]>;
            for (const [key, messages] of Object.entries(errors)) {
              const fieldKey = key.charAt(0).toLowerCase() + key.slice(1);
              const ctrl = (this.form.controls as Record<string, any>)[fieldKey];
              if (ctrl) {
                ctrl.setErrors({ backend: messages[0] });
              }
            }
            this.serverError.set('Lütfen formdaki hataları düzeltin.');
          } else {
            // err hem parsed body (errorCode/message) hem de HttpErrorResponse olabilir
            const msg = err?.message ?? err?.error?.message ?? 'Kayıt oluşturulamadı. Tekrar deneyin.';
            this.serverError.set(msg);
          }
        },
      });
  }
}
