import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface Toast {
  id: number;
  type: ToastType;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly _toasts$ = new BehaviorSubject<Toast[]>([]);
  readonly toasts$ = this._toasts$.asObservable();

  success(message: string): void { this.add('success', message); }
  error(message: string): void   { this.add('error', message);   }
  warning(message: string): void { this.add('warning', message); }
  info(message: string): void    { this.add('info', message);    }

  remove(id: number): void {
    this._toasts$.next(this._toasts$.value.filter(t => t.id !== id));
  }

  private add(type: ToastType, message: string): void {
    const toast: Toast = { id: Date.now() + Math.random(), type, message };
    this._toasts$.next([...this._toasts$.value, toast]);
    setTimeout(() => this.remove(toast.id), 4000);
  }
}
