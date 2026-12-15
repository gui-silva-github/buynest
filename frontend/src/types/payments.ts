import type { PaymentMethod } from './orders';

export type PaymentStatus = 'Pending' | 'Approved' | 'Rejected';
export type PaymentProvider = 'Stripe';

export interface Payment {
  id: string;
  orderId: string;
  amount: number;
  method: PaymentMethod;
  provider: PaymentProvider;
  status: PaymentStatus;
  providerReference: string | null;
  failureReason: string | null;
  createdAt: string;
  updatedAt: string | null;
}

/** Chave publicável (pk_...) - pública por definição; o backend é a única fonte de configuração. */
export interface StripeConfig {
  publishableKey: string;
  liveMode: boolean;
}

/** O que o cliente precisa fazer para concluir um pagamento pendente. */
export type PaymentAction =
  | { type: 'card_authentication'; clientSecret: string }
  | {
      type: 'pix';
      pixCode: string;
      pixImageUrl: string | null;
      expiresAt: string | null;
      hostedInstructionsUrl: string | null;
    };