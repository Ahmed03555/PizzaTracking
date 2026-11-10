import Image from 'next/image';
import { formatPrice } from '@/lib/api';
import type { Pizza } from '@/lib/types';
import AddToCartButton from './AddToCartButton';

/**
 * SERVER component: rendered to HTML on the server (SSR), ships no JS of its own.
 * Only the "Add" button is a client island. next/image → lazy loading + AVIF/WebP + responsive sizes.
 */
export default function PizzaCard({ pizza, priority = false }: { pizza: Pizza; priority?: boolean }) {
  return (
    <article className="card">
      <div className="card-image">
        {pizza.imageUrl ? (
          <Image
            src={pizza.imageUrl}
            alt={pizza.name}
            fill
            sizes="(max-width: 640px) 100vw, (max-width: 1080px) 50vw, 25vw"
            // Only the first row is loaded eagerly (LCP); everything else is lazy.
            priority={priority}
            loading={priority ? undefined : 'lazy'}
            style={{ objectFit: 'cover' }}
          />
        ) : (
          <div className="card-image-placeholder" aria-hidden="true">🍕</div>
        )}
      </div>
      <div className="card-body">
        <h3>{pizza.name}</h3>
        {pizza.description && <p className="muted">{pizza.description}</p>}
        <div className="card-footer">
          <strong>{formatPrice(pizza.price)}</strong>
          <AddToCartButton pizzaId={pizza.id} disabled={!pizza.isAvailable} />
        </div>
      </div>
    </article>
  );
}
