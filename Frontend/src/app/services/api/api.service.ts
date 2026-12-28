import { HttpClient, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { filter, map, Observable } from 'rxjs';

/**
 * Sends the requests that the generated client makes. They go through the `HttpClient` of Angular, so the interceptor turns a
 * failure into an `AppError`, and a request that nobody waits for any more is canceled.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  send<T>(request: HttpRequest<T>): Observable<T> {
    return this.http.request<T>(request).pipe(
      filter((event): event is HttpResponse<T> => event instanceof HttpResponse),
      map(({ body }) => body as T),
    );
  }

  /** For a request whose answer has nothing for the page. */
  done(request: HttpRequest<unknown>): Observable<void> {
    return this.send(request).pipe(map(() => undefined));
  }

  /** The client takes every answer for JSON. */
  file(request: HttpRequest<unknown>): Observable<Blob> {
    return this.send(request.clone({ responseType: 'blob' }) as HttpRequest<Blob>);
  }
}
