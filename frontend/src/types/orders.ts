export type OrderStatus = 'Pending' | 'Confirmed' | 'Cancelled';
export type PaymentMethod = 'CreditCard' | 'Pix';

export const ORDER_STATUSES: OrderStatus[] = ['Pending', 'Confirmed', 'Cancelled'];

export interface OrderListItem {
  id: string;
  number: string;
  customerName: string;
  status: OrderStatus;
  paymentMethod: PaymentMethod;
  total: number;
  itemsCount: number;
  createdAt: string;
}

export interface OrderItem {
  productId: string;
  sku: string;
  productName: string;
  unitPrice: number;
  quantity: number;
  subtotal: number;
}

/** Passos da saga registrados na linha do tempo (mesmos nomes do enum OrderTimelineStep no backend). */
export type OrderTimelineStep =
  | 'OrderPlaced'
  | 'StockReserved'
  | 'StockReservationFailed'
  | 'PaymentRequested'
  | 'PaymentApproved'
  | 'PaymentRejected'
  | 'StockConfirmed'
  | 'StockReleased'
  | 'OrderConfirmed'
  | 'OrderCancelled';

export interface OrderTimelineEntry {
  step: OrderTimelineStep;
  /** Motivo da falha ou meio de pagamento, conforme o passo. */
  detail: string | null;
  occurredAt: string;
}

export interface Order extends Omit<OrderListItem, 'itemsCount'> {
  customerId: string;
  cancelReason: string | null;
  updatedAt: string | null;
  items: OrderItem[];
  timeline: OrderTimelineEntry[];
}

export interface PlaceOrderDto {
  paymentMethod: PaymentMethod;
  /** Cartão: PaymentMethod do Stripe ("pm_..."). Nunca o número do cartão. */
  paymentToken?: string;
  items: { productId: string; quantity: number }[];
}

/** Evento recebido via WebSocket (SignalR). */
export interface OrderStatusChangedEvent {
  orderId: string;
  number: string;
  status: OrderStatus;
  reason: string | null;
}

/** Evento recebido via WebSocket a cada passo da saga. */
export interface OrderTimelineUpdatedEvent extends OrderTimelineEntry {
  orderId: string;
}