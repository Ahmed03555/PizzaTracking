'use client';

import { useCallback } from 'react';
import dynamic from 'next/dynamic';
import useSWR from 'swr';
import { formatPrice, swrFetcher } from '@/lib/api';
import type { DriverLocation, OrderDetails, OrderStatus } from '@/lib/types';
import { useOrderTracking } from '@/hooks/useOrderTracking';
import OrderTimeline from '@/components/OrderTimeline';
import { OrderTrackingSkeleton, Skeleton } from '@/components/Skeleton';

// LAZY: Leaflet is only downloaded when a map is actually shown (after OutForDelivery).
const DriverMap = dynamic(() => import('@/components/DriverMap'), {
  ssr: false,
  loading: () => <Skeleton className="skeleton-map" />,
});

export default function TrackingView({ orderId }: { orderId: string }) {
  // One fetch on load; afterwards SignalR pushes changes (no polling).
  const { data: order, error, mutate } = useSWR<OrderDetails>(`/api/orders/${orderId}`, swrFetcher, {
    revalidateOnFocus: false,
  });

  // Local updates from SignalR → only the parts that changed re-render
  // (OrderTimeline is memoized, so GPS pings don't touch it).
  const onStatusChanged = useCallback(
    (status: OrderStatus) => {
      void mutate((current) => (current ? { ...current, status } : current), { revalidate: status === 'OutForDelivery' });
    },
    [mutate],
  );

  const onDriverLocation = useCallback(
    (location: DriverLocation) => {
      void mutate((current) => (current ? { ...current, driverLocation: location } : current), { revalidate: false });
    },
    [mutate],
  );

  const refetch = useCallback(() => void mutate(), [mutate]);

  useOrderTracking(orderId, {
    onStatusChanged,
    onDriverLocation,
    onDriverAssigned: refetch,
    onReconnected: refetch, // catch events missed while offline
  });

  if (error) return <p className="badge danger">Order not found.</p>;
  if (!order) return <OrderTrackingSkeleton />;

  const showMap = order.status === 'OutForDelivery';
  const destination =
    order.deliveryLatitude != null && order.deliveryLongitude != null
      ? { latitude: order.deliveryLatitude, longitude: order.deliveryLongitude }
      : null;

  return (
    <div className="tracking">
      <h1>Order #{order.orderNumber}</h1>
      <OrderTimeline status={order.status} />

      {order.driver && (
        <p>
          Driver: <strong>{order.driver.name ?? 'Assigned'}</strong>
        </p>
      )}

      {showMap && <DriverMap driver={order.driverLocation} destination={destination} />}

      <section className="summary">
        <h2>Summary</h2>
        <ul>
          {order.items.map((i) => (
            <li key={i.pizzaId}>
              {i.quantity} × {i.pizzaName} — {formatPrice(i.lineTotal)}
            </li>
          ))}
        </ul>
        <p>
          Total: <strong>{formatPrice(order.totalAmount)}</strong>
        </p>
        <p className="muted">{order.deliveryAddress}</p>
      </section>
    </div>
  );
}
