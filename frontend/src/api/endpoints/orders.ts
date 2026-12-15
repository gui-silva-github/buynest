import { http } from '@/api/httpClient';
import type { ListParams, PagedResult } from '@/types/api';
import type { Order, OrderListItem, PlaceOrderDto } from '@/types/orders';

export const OrdersApi = {
    list: (params: ListParams) => http.get<PagedResult<OrderListItem>>('/api/orders', params),
    getById: (id: string) => http.get<Order>(`/api/order/${id}`),
    place: (dto: PlaceOrderDto) => http.post<{ id: string }>('/api/orders', dto),
};

export const orderKeys = {
    all: ['orders'] as const,
    list: (params: ListParams) => ['orders', 'list', params] as const,
    detail: (id: string) => ['orders', 'detail', id] as const,
};