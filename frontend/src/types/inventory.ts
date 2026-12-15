export type MovementType = 'Entry' | 'Exit' | 'Adjustment' | 'Reservation' | 'ReservationRelease' | 'Sale';
export type ManualMovementType = Extract<MovementType, 'Entry' | 'Exit' | 'Adjustment'>;

export interface StockItem {
  id: string;
  productId: string;
  sku: string;
  productName: string;
  quantityOnHand: number;
  quantityReserved: number;
  quantityAvailable: number;
  minimumQuantity: number;
  isBelowMinimum: boolean;
  updatedAt: string;
}

export interface StockMovement {
  id: string;
  type: MovementType;
  quantityDelta: number;
  balanceAfter: number;
  reason: string | null;
  createdBy: string | null;
  orderId: string | null;
  createdAt: string;
}

export interface RegisterMovementDto {
  type: ManualMovementType;
  quantity: number;
  reason: string | null;
}