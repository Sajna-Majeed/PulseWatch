import { Injectable, inject } from '@angular/core';
import { EMPTY, Observable, expand, reduce } from 'rxjs';
import { Endpoint, EndpointListQuery, EndpointWriteRequest, PagedResult } from '../models/endpoint';
import { ApiClient } from './api-client';

@Injectable({ providedIn: 'root' })
export class EndpointService {
  private readonly api = inject(ApiClient);

  list(query: EndpointListQuery = {}): Observable<PagedResult<Endpoint>> {
    return this.api.get<PagedResult<Endpoint>>('/api/endpoints', {
      page: query.page ?? 1,
      pageSize: query.pageSize ?? 20,
      isActive: query.isActive ?? undefined,
      search: query.search ?? undefined
    });
  }

  listAll(): Observable<Endpoint[]> {
    const pageSize = 100;
    return this.list({ page: 1, pageSize }).pipe(
      expand((page) =>
        page.page < page.totalPages ? this.list({ page: page.page + 1, pageSize }) : EMPTY
      ),
      reduce((items, page) => items.concat(page.items), [] as Endpoint[])
    );
  }

  getById(id: string): Observable<Endpoint> {
    return this.api.get<Endpoint>(`/api/endpoints/${id}`);
  }

  create(request: EndpointWriteRequest): Observable<Endpoint> {
    return this.api.post<Endpoint>('/api/endpoints', request);
  }

  update(id: string, request: EndpointWriteRequest): Observable<Endpoint> {
    return this.api.put<Endpoint>(`/api/endpoints/${id}`, request);
  }

  enable(id: string): Observable<Endpoint> {
    return this.api.post<Endpoint>(`/api/endpoints/${id}/enable`);
  }

  disable(id: string): Observable<Endpoint> {
    return this.api.post<Endpoint>(`/api/endpoints/${id}/disable`);
  }

  delete(id: string): Observable<{ id: string }> {
    return this.api.delete<{ id: string }>(`/api/endpoints/${id}`);
  }

  namesById(endpoints: Endpoint[]): Map<string, string> {
    return new Map(endpoints.map((endpoint) => [endpoint.id, endpoint.name]));
  }
}
