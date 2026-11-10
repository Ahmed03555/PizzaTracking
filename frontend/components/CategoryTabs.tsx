import Link from 'next/link';
import type { Category } from '@/lib/types';

/** Server component: plain links, zero client JS. Next.js prefetches the target pages. */
export default function CategoryTabs({ categories, activeId }: { categories: Category[]; activeId?: string }) {
  return (
    <nav className="tabs" aria-label="Categories">
      <Link href="/" className={!activeId ? 'tab active' : 'tab'}>
        All
      </Link>
      {categories.map((c) => (
        <Link key={c.id} href={`/?category=${c.id}`} className={c.id === activeId ? 'tab active' : 'tab'}>
          {c.name} <span className="muted">({c.pizzaCount})</span>
        </Link>
      ))}
    </nav>
  );
}
