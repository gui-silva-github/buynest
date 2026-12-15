import { http } from '@/api/httpClient';
import type { ListParams, PagedResult } from '@/types/api';
import type { RegisterMovementDto, StockItem, StockMovement } from '@/types/inventory';

export const InventoryApi = {
    list: (params: ListParams) => http.get<PagedResult<StockItem>>('/api/inventory/', params),
    getByProduct: (productId: string) => http.get<StockItem>(`/api/inventory/${productId}`),
    movements: (productId: string, params: ListParams) =>
        http.get<PagedResult<StockMovement>>(`/api/inventory/${productId}/movements`, params),
    registerMovement: (productId: string, dto: RegisterMovementDto) =>
        http.post<void>(`/api/inventory/${productId}/movements`, dto),
    setMinimum: (productId: string, minimumQuantity: number) =>
        http.put(`/api/inventory/${productId}/minimum`, { minimumQuantity }),
};

export const inventoryKeys = {
    all: ['inventory'] as const,
    list: (params: ListParams) => ['inventory', 'list', params] as const,
    detail: (productId: string) => ['inventory', 'detail', productId] as const,
    movements: (productId: string, params: ListParams) =>
        ['inventory', 'movements', productId, params] as const,
};