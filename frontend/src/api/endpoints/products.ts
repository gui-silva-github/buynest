import { http } from '@/api/httpClient';
import type { ListParams, PagedResult } from '@/types/api';
import type {
  ChangeStatusDto,
  CreateProductDto,
  Product,
  ProductListItem,
  StatusHistoryEntry,
  UpdateProductDto,
} from '@/types/catalog';

/** "Controller" do front para o recurso Produtos - uma função por endpoint. */
export const ProductsApi = {
  list: (params: ListParams) => http.get<PagedResult<ProductListItem>>('/api/products', params), // GetAll / GetSearch
  getById: (id: string) => http.get<Product>(`/api/products/${id}`), // GetBy
  history: (id: string) => http.get<StatusHistoryEntry[]>(`/api/products/${id}/history`),
  create: (dto: CreateProductDto) => http.post<{ id: string }>('/api/products', dto), // Post
  update: (id: string, dto: UpdateProductDto) => http.put(`/api/products/${id}`, dto), // Put
  changeStatus: (id: string, dto: ChangeStatusDto) => http.patch(`/api/products/${id}/status`, dto),
  remove: (id: string) => http.delete(`/api/products/${id}`), // Delete
};

/** Chaves do React Query centralizadas (usadas para cache e invalidateQueries). */
export const productKeys = {
  all: ['products'] as const,
  list: (params: ListParams) => ['products', 'list', params] as const,
  detail: (id: string) => ['products', 'detail', id] as const,
  history: (id: string) => ['products', 'history', id] as const,
};
