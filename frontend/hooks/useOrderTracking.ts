'use client';

import { useEffect, useRef } from 'react';
import { HubConnectionBuilder, LogLevel, HttpTransportType } from '@microsoft/signalr';
import { PUBLIC_API_URL } from '@/lib/api';
import { getAccessToken } from '@/lib/auth';
import type { DriverLocation, OrderStatus } from '@/lib/types';

interface Handlers {
  onStatusChanged: (status: OrderStatus) => void;
  onDriverLocation: (location: DriverLocation) => void;
  onDriverAssigned: () => void;
  /** Called after (re)connect so the page can re-fetch state it may have missed. */
  onReconnected: () => void;
}

/**
 * Live updates through SignalR - NO polling (docs §20.3).
 * WebSockets only (skipNegotiation) → no sticky sessions needed behind the load balancer.
 */
export function useOrderTracking(orderId: string, handlers: Handlers): void {
  // Latest handlers in a ref → the connection is created ONCE per order and never
  // torn down just because the parent re-rendered with new callback identities.
  const handlersRef = useRef(handlers);
  handlersRef.current = handlers;

  useEffect(() => {
    const h = () => handlersRef.current;

    const connection = new HubConnectionBuilder()
      .withUrl(`${PUBLIC_API_URL}/hubs/order-tracking`, {
        accessTokenFactory: () => getAccessToken() ?? '',
        transport: HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build();

    connection.on('OrderStatusChanged', (m: { orderId: string; status: OrderStatus }) => {
      if (m.orderId === orderId) h().onStatusChanged(m.status);
    });
    connection.on('DriverLocationUpdated', (m: DriverLocation & { orderId: string }) => {
      if (m.orderId === orderId) h().onDriverLocation(m);
    });
    connection.on('DriverAssigned', (m: { orderId: string }) => {
      if (m.orderId === orderId) h().onDriverAssigned();
    });

    const join = () => connection.invoke('JoinOrderGroup', orderId);

    connection.onreconnected(async () => {
      await join();
      h().onReconnected();
    });

    let disposed = false;
    connection
      .start()
      .then(() => (disposed ? undefined : join()))
      .catch((err) => console.warn('SignalR connection failed', err));

    return () => {
      disposed = true;
      void connection.stop();
    };
  }, [orderId]);
}
