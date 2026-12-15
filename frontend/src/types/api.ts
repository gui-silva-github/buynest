/** Espelha o PagedResult<T> do backend. Padrão: pageIndex = 1, pageSize = 10. */
export interface PagedResult<T> {
  items: T[];
  pageIndex: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
}

export interface ListParams {
  pageIndex: number;
  pageSize: number;
  search?: string;
  [filter: string]: string | number | boolean | undefined;
}

/** Schema único de erro das APIs (ApiErrorResponse no backend). */
export interface ApiErrorBody {
  code: string;
  message: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}

export const DEFAULT_PAGE_SIZE = 10;
export const FIRST_PAGE = 1;