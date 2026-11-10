import { PizzaGridSkeleton, Skeleton } from '@/components/Skeleton';

/** Streamed instantly while the server renders the menu (React Suspense). */
export default function Loading() {
  return (
    <>
      <section className="toolbar">
        <Skeleton className="skeleton-input" />
        <Skeleton className="skeleton-line w-60" />
      </section>
      <PizzaGridSkeleton />
    </>
  );
}
