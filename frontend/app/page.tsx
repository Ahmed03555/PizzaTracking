import { Suspense } from 'react';
import Link from 'next/link';
import { api } from '@/lib/api';
import type { Category, PagedResult, Pizza } from '@/lib/types';
import CategoryTabs from '@/components/CategoryTabs';
import PizzaCard from '@/components/PizzaCard';
import SearchBox from '@/components/SearchBox';

/**
 * Menu page – SERVER-SIDE RENDERED.
 * - HTML arrives with the pizzas already in it (fast first paint, SEO friendly).
 * - Categories and pizzas are fetched IN PARALLEL (Promise.all), not one after the other.
 * - Responses are cached by Next.js for 60 s (and by the API's HybridCache).
 */
export const revalidate = 60;

interface PageProps {
  searchParams: Promise<{ category?: string; search?: string; page?: string }>;
}

export default async function MenuPage({ searchParams }: PageProps) {
  const { category, search, page } = await searchParams;

  const query = new URLSearchParams({ pageNumber: page ?? '1', pageSize: '12' });
  if (category) query.set('categoryId', category);
  if (search) query.set('search', search);

  const [categories, pizzas] = await Promise.all([
    api<Category[]>('/api/categories', { auth: false, revalidate: 300, tags: ['categories'] }),
    api<PagedResult<Pizza>>(`/api/pizzas?${query}`, { auth: false, revalidate: 60, tags: ['pizzas'] }),
  ]);

  const pageNumber = pizzas.pageNumber;
  const link = (n: number) => {
    const p = new URLSearchParams(query);
    p.delete('pageSize');
    p.delete('pageNumber');
    p.set('page', String(n));
    if (category) p.set('category', category);
    p.delete('categoryId');
    return `/?${p}`;
  };

  return (
    <>
      <section className="toolbar">
        {/* SearchBox reads the URL on the client → needs a Suspense boundary. */}
        <Suspense fallback={<div className="search" />}>
          <SearchBox />
        </Suspense>
        <CategoryTabs categories={categories} activeId={category} />
      </section>

      {pizzas.items.length === 0 ? (
        <p className="muted">No pizzas found.</p>
      ) : (
        <div className="grid">
          {pizzas.items.map((pizza, i) => (
            // First row eager (LCP), rest lazy.
            <PizzaCard key={pizza.id} pizza={pizza} priority={i < 4} />
          ))}
        </div>
      )}

      {pizzas.totalPages > 1 && (
        <nav className="pagination" aria-label="Pages">
          {pizzas.hasPreviousPage && <Link href={link(pageNumber - 1)}>← Previous</Link>}
          <span>
            Page {pageNumber} / {pizzas.totalPages}
          </span>
          {pizzas.hasNextPage && <Link href={link(pageNumber + 1)}>Next →</Link>}
        </nav>
      )}
    </>
  );
}
