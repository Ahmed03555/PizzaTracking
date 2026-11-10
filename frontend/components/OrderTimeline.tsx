import { memo } from 'react';
import type { OrderStatus } from '@/lib/types';

const STEPS: { status: OrderStatus; label: string }[] = [
  { status: 'Pending', label: 'Order placed' },
  { status: 'Confirmed', label: 'Confirmed' },
  { status: 'Preparing', label: 'Preparing' },
  { status: 'Ready', label: 'Ready' },
  { status: 'OutForDelivery', label: 'Out for delivery' },
  { status: 'Delivered', label: 'Delivered' },
];

/** memo: driver GPS updates (every 5 s) re-render the map, NOT the timeline. */
function OrderTimeline({ status }: { status: OrderStatus }) {
  if (status === 'Cancelled') return <p className="badge danger">Order cancelled</p>;

  const current = STEPS.findIndex((s) => s.status === status);
  return (
    <ol className="timeline">
      {STEPS.map((step, i) => (
        <li key={step.status} className={i < current ? 'done' : i === current ? 'current' : ''}>
          {i <= current ? '✓ ' : ''}
          {step.label}
        </li>
      ))}
    </ol>
  );
}

export default memo(OrderTimeline);
