// Shapes returned by the PizzaTracking API (camelCase JSON, enums as strings).

export type OrderStatus =
  | 'Pending'
  | 'Confirmed'
  | 'Preparing'
  | 'Ready'
  | 'OutForDelivery'
  | 'Delivered'
  | 'Cancelled';

export type DeliveryStatus = 'Assigned' | 'Accepted' | 'InTransit' | 'Completed' | 'Cancelled';

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export interface Category {
  id: string;
  name: string;
  description?: string | null;
  pizzaCount: number;
}

export interface Pizza {
  id: string;
  name: string;
  description?: string | null;
  price: number;
  imageUrl?: string | null;
  isAvailable: boolean;
  categoryId: string;
  categoryName: string;
}

export interface PizzaSuggestion {
  id: string;
  name: string;
}

export interface CartItem {
  id: string;
  pizzaId: string;
  pizzaName: string;
  imageUrl?: string | null;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  isAvailable: boolean;
}

export interface Cart {
  items: CartItem[];
  total: number;
  itemCount: number;
}

export interface DriverLocation {
  latitude: number;
  longitude: number;
  recordedAt: string;
}

export interface OrderDetails {
  id: string;
  orderNumber: string;
  status: OrderStatus;
  totalAmount: number;
  deliveryAddress: string;
  deliveryLatitude?: number | null;
  deliveryLongitude?: number | null;
  notes?: string | null;
  cancelledReason?: string | null;
  timeline: {
    createdAt: string;
    confirmedAt?: string | null;
    preparingAt?: string | null;
    readyAt?: string | null;
    outForDeliveryAt?: string | null;
    deliveredAt?: string | null;
    cancelledAt?: string | null;
  };
  items: { pizzaId: string; pizzaName: string; unitPrice: number; quantity: number; lineTotal: number }[];
  driver?: { driverId: string; name?: string | null; deliveryStatus: DeliveryStatus } | null;
  driverLocation?: DriverLocation | null;
}

export interface AuthResponse {
  userId: string;
  email: string;
  displayName: string;
  roles: string[];
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}

export interface ProblemDetails {
  status: number;
  title: string;
  code?: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}
