import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, finalize, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { TenantService } from './tenant.service';

let refreshing = false;

/** Adjunta JWT + X-Tenant-Id; ante un 401 intenta renovar el token una vez. */
export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const tenant = inject(TenantService);

  return next(withHeaders(req, auth, tenant)).pipe(
    catchError((error: HttpErrorResponse) => {
      const isAuthRequest = req.url.includes('/api/auth/');
      if (error.status !== 401 || isAuthRequest || refreshing) {
        return throwError(() => error);
      }

      refreshing = true;
      return auth.refresh().pipe(
        catchError((refreshError) => {
          auth.logout();
          return throwError(() => refreshError);
        }),
        switchMap(() => next(withHeaders(req, auth, tenant))),
        finalize(() => (refreshing = false)),
      );
    }),
  );
};

function withHeaders<T>(req: HttpRequest<T>, auth: AuthService, tenant: TenantService) {
  const token = auth.token;
  const tenantId = tenant.tenantId;
  return req.clone({
    setHeaders: {
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(tenantId ? { 'X-Tenant-Id': tenantId } : {}),
    },
  });
}
