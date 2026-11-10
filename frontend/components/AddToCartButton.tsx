'use client';

import { memo, useCallback, useState } from 'react';
import { useRouter } from 'next/navigation';
import { api, ApiError } from '@/lib/api';
import { getAccessToken } from '@/lib/auth';

/** Small client island: the rest of the card stays a server component (less JS shipped). */
function AddToCartButton({ pizzaId, disabled }: { pizzaId: string; disabled?: boolean }) {
  const router = useRouter();
  const [state, setState] = useState<'idle' | 'busy' | 'done' | 'error'>('idle');

  const add = useCallback(async () => {
    if (!getAccessToken()) {
      router.push('/login');
      return;
    }
    setState('busy'); // also blocks double clicks → no duplicate POSTs
    try {
      await api('/api/cart/items', { method: 'POST', body: { pizzaId, quantity: 1 } });
      setState('done');
      setTimeout(() => setState('idle'), 1200);
    } catch (e) {
      setState('error');
      if (e instanceof ApiError && e.problem.status === 401) router.push('/login');
    }
  }, [pizzaId, router]);

  return (
    <button className="btn" onClick={add} disabled={disabled || state === 'busy'}>
      {disabled ? 'Sold out' : state === 'busy' ? 'Adding…' : state === 'done' ? 'Added ✓' : 'Add'}
    </button>
  );
}

export default memo(AddToCartButton);
