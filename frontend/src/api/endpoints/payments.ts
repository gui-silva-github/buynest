import { http } from '@/api/httpClient';
import type { ListParams, PagedResult } from '@/types/api';
import type { Payment, PaymentAction, StripeConfig } from '@/types/payments';

export const PaymentsApi = {
    list: (params: ListParams) => http.get<PagedResult<Payment>>('/api/payments', params),
    byOrder: (orderId: string) => http.get<Payment>(`/api/payments/by-order/${orderId}`),
    config: () => http.get<StripeConfig>('/api/payments/config'),
    /** 3D Secure ou Pix pendente; 204 (sem ação) vira null */
    action: async (orderId: string) =>
        (await http.get<PaymentAction | undefined>(`/api/payments/by-order/${orderId}/action`)) ?? null,
};

export const paymentKeys = {
    all: ['payments'] as const,
    list: (params: ListParams) => ['payments', 'list', params] as const,
    byOrder: (orderId: string) => ['payments', 'by-order', orderId] as const,
    // debaixo de byOrder: invalidar o pagamento também recarrega a ação pendente
    action: (orderId: string) => ['payments', 'by-order', orderId, 'action'] as const,
    config: ['payments', 'config'] as const,
};