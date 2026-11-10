'use client';

import { useEffect, useState } from 'react';

/**
 * Returns `value` only after it stopped changing for `delayMs`.
 * Typing "margherita" (10 keystrokes) → ONE autocomplete request instead of 10.
 */
export function useDebounce<T>(value: T, delayMs = 300): T {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const id = setTimeout(() => setDebounced(value), delayMs);
    return () => clearTimeout(id);
  }, [value, delayMs]);

  return debounced;
}
