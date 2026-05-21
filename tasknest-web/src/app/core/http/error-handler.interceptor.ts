import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../../shared/components/toast/toast.service';

/**
 * Global HTTP hata yönetimi.
 * 400 validation → caller'a bırak (form hataları için).
 * 422 business rule → toast + caller'a bırak.
 * 403 forbidden → toast.
 * 5xx server error → toast.
 */
export const errorHandlerInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError(error => {
      const status = error.status as number;

      if (status === 400) {
        // Form validation — caller halleder
        return throwError(() => error.error ?? error);
      }

      if (status === 422) {
        const msg = error.error?.message ?? 'İşlem gerçekleştirilemedi.';
        toast.warning(msg);
        return throwError(() => error.error ?? error);
      }

      if (status === 404) {
        return throwError(() => error.error ?? error);
      }

      if (status === 409) {
        return throwError(() => error.error ?? error);
      }

      if (status === 403) {
        toast.error('Bu işlem için yetkiniz yok.');
        return throwError(() => error.error ?? error);
      }

      if (status >= 500) {
        toast.error('Sunucu hatası. Lütfen tekrar deneyin.');
      }

      return throwError(() => error);
    })
  );
};
