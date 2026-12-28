export interface Endpoint {
  id: string;
  name: string;
  baseUrl: string;
  httpMethod: string;
  description: string | null;
  isActive: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface EndpointListQuery {
  page?: number;
  pageSize?: number;
  isActive?: boolean | null;
  search?: string | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface EndpointWriteRequest {
  name: string;
  baseUrl: string;
  httpMethod: string;
  description?: string | null;
  isActive?: boolean;
}

export const HTTP_METHODS = ['GET', 'POST', 'PUT', 'PATCH', 'DELETE', 'HEAD', 'OPTIONS'] as const;
