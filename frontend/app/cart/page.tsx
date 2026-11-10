'use client';

import { memo, useCallback, useState } from 'react';
import { useRouter } from 'next/navigation';
import useSWR from 'swr';
import { api, ApiError, formatPrice, swrFetcher } from '@/lib/api';
import type { Cart, CartItem } from '@/lib/types';
import { CartSkeleton } from '@/components/Skeleton';

/** memo row: changing one quantity re-renders that row only. */
const CartRow = memo(function CartRow({
  item,
  onQuantity,
  onRemove,
}: {
  item: CartItem;
  onQuantity: (id: string, quantity: number) => void;
  onRemove: (id: string) => void;
}) {
  return (
    <div className="cart-row">
      <span>{item.pizzaName}</span>
      <input
        type="number"
        min={1}
        max={20}
        value={item.quantity}
        aria-label={`Quantity of ${item.pizzaName}`}
        onChange={(e) => onQuantity(item.id, Number(e.target.value))}
      />
      <span>{formatPrice(item.lineTotal)}</span>
      <button className="btn ghost" onClick={() => onRemove(item.id)}>
        Remove
      </button>
    </div>
  );
});

export default function CartPage() {
  const router = useRouter();
  const { data: cart, mutate, isLoading } = useSWR<Cart>('/api/cart', swrFetcher);
  const [address, setAddress] = useState('');
  const [placing, setPlacing] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const onQuantity = useCallback(
    async (id: string, quantity: number) => {
      if (quantity < 1 || quantity > 20) return;
      await api(`/api/cart/items/${id}`, { method: 'PUT', body: { quantity } });
      void mutate();
    },
    [mutate],
  );

  const onRemove = useCallback(
    async (id: string) => {
      await api(`/api/cart/items/${id}`, { method: 'DELETE' });
      void mutate();
    },
    [mutate],
  );

  const placeOrder = async () => {
    if (placing) return; // guard against double submit
    setPlacing(true);
    setMessage(null);
    try {
      const result = await api<{ orderId: string }>('/api/orders', {
        method: 'POST',
        body: { deliveryAddress: address, latitude: null, longitude: null, notes: null },
      });
      router.push(`/orders/${result.orderId}`);
    } catch (e) {
      setMessage(e instanceof ApiError ? e.problem.title : 'Could not place the order.');
      setPlacing(false);
    }
  };

  if (isLoading) return <CartSkeleton />;
  if (!cart || cart.items.length === 0) return <p className="muted">Your cart is empty.</p>;

  return (
    <div className="cart">
      <h1>Your cart</h1>
      {cart.items.map((item) => (
        <CartRow key={item.id} item={item} onQuantity={onQuantity} onRemove={onRemove} />
      ))}
      <p>
        Total: <strong>{formatPrice(cart.total)}</strong>
      </p>
      <input
        className="input"
        placeholder="Delivery address"
        value={address}
        onChange={(e) => setAddress(e.target.value)}
      />
      <button className="btn" disabled={placing || address.trim().length < 5} onClick={placeOrder}>
        {placing ? 'Placing…' : 'Place order (cash on delivery)'}
      </button>
      {message && <p className="badge danger">{message}</p>}
    </div>
  );
}
