import {
  ChangeDetectionStrategy,
  Component,
  inject,
} from '@angular/core';
import { AsyncPipe } from '@angular/common';
import { ToastService, Toast } from './toast.service';

@Component({
  selector: 'tn-toast-container',
  standalone: true,
  imports: [AsyncPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toast-container" role="region" aria-label="Bildirimler" aria-live="polite">
      @for (toast of toasts$ | async; track toast.id) {
        <div
          class="toast toast-{{ toast.type }}"
          role="alert"
          (click)="toastService.remove(toast.id)"
        >
          <span class="toast-message">{{ toast.message }}</span>
          <button
            class="toast-close"
            (click)="toastService.remove(toast.id)"
            aria-label="Kapat"
          >&#x2715;</button>
        </div>
      }
    </div>
  `,
  styles: [`
    .toast-container {
      position: fixed;
      top: 16px;
      right: 16px;
      z-index: var(--z-toast);
      display: flex;
      flex-direction: column;
      gap: 8px;
      max-width: 380px;
    }

    .toast {
      display: flex;
      align-items: flex-start;
      gap: 12px;
      padding: 12px 16px;
      border-radius: var(--radius-md);
      border: 1px solid var(--border-default);
      background: var(--bg-card);
      box-shadow: var(--shadow-md);
      cursor: pointer;
      animation: toast-in 200ms ease;
    }

    @keyframes toast-in {
      from { opacity: 0; transform: translateX(16px); }
      to   { opacity: 1; transform: translateX(0); }
    }

    .toast-success { border-left: 3px solid var(--success); }
    .toast-error   { border-left: 3px solid var(--danger);  }
    .toast-warning { border-left: 3px solid var(--warning); }
    .toast-info    { border-left: 3px solid var(--accent);  }

    .toast-message {
      flex: 1;
      font-size: 14px;
      color: var(--text-primary);
      line-height: 1.4;
    }

    .toast-close {
      background: none;
      border: none;
      cursor: pointer;
      color: var(--text-tertiary);
      font-size: 14px;
      padding: 0 2px;
      line-height: 1;

      &:hover { color: var(--text-secondary); }
    }
  `],
})
export class ToastContainerComponent {
  protected readonly toastService = inject(ToastService);
  protected readonly toasts$      = this.toastService.toasts$;
}
