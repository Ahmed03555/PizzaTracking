// Skeleton placeholders shown while data loads → the layout does not jump (better CLS)
// and the user immediately sees the shape of the page. Pure CSS, zero JS cost.

export function Skeleton({ className = '' }: { className?: string }) {
  return <div className={`skeleton ${className}`} aria-hidden="true" />;
}

export function PizzaCardSkeleton() {
  return (
    <div className="card">
      <Skeleton className="skeleton-image" />
      <div className="card-body">
        <Skeleton className="skeleton-line w-60" />
        <Skeleton className="skeleton-line w-90" />
        <Skeleton className="skeleton-line w-30" />
      </div>
    </div>
  );
}

export function PizzaGridSkeleton({ count = 8 }: { count?: number }) {
  return (
    <div className="grid" role="status" aria-label="Loading menu">
      {Array.from({ length: count }, (_, i) => (
        <PizzaCardSkeleton key={i} />
      ))}
    </div>
  );
}

export function OrderTrackingSkeleton() {
  return (
    <div className="tracking" role="status" aria-label="Loading order">
      <Skeleton className="skeleton-line w-30 tall" />
      <div className="timeline">
        {Array.from({ length: 6 }, (_, i) => (
          <Skeleton key={i} className="skeleton-line w-60" />
        ))}
      </div>
      <Skeleton className="skeleton-map" />
    </div>
  );
}

export function CartSkeleton() {
  return (
    <div role="status" aria-label="Loading cart">
      {Array.from({ length: 3 }, (_, i) => (
        <div key={i} className="cart-row">
          <Skeleton className="skeleton-thumb" />
          <Skeleton className="skeleton-line w-60" />
        </div>
      ))}
    </div>
  );
}
