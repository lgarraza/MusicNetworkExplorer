import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      const message =
        error.status === 0
          ? 'Unable to reach the server. Please check your connection.'
          : error.status === 404
            ? 'The requested resource was not found.'
            : `Request failed (${error.status}): ${error.statusText}`;

      console.error(`[HTTP Error] ${req.method} ${req.url}: ${message}`, error);
      return throwError(() => new Error(message));
    }),
  );
};
