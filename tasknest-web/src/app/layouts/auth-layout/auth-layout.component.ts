import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

/**
 * Auth sayfaları için merkezi kart layout.
 * DESIGN_SYSTEM.md Section 8 — Auth Pages.
 */
@Component({
  selector: 'tn-auth-layout',
  standalone: true,
  imports: [RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="auth-layout">
      <div class="auth-card-wrapper">
        <div class="auth-brand">TaskNest</div>
        <router-outlet />
      </div>
    </div>
  `,
  styles: [`
    .auth-layout {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      background: var(--bg-page);
      padding: var(--space-6);
    }

    .auth-card-wrapper {
      width: 100%;
      max-width: 400px;
    }

    .auth-brand {
      text-align: center;
      font-size: var(--text-xl);
      font-weight: 600;
      color: var(--text-primary);
      letter-spacing: -0.01em;
      margin-bottom: var(--space-8);
    }
  `],
})
export class AuthLayoutComponent {}
