'use client';

import { useEffect, useRef, useState, useTransition } from 'react';
import { usePathname, useRouter, useSearchParams } from 'next/navigation';
import { api } from '@/lib/api';
import type { PizzaSuggestion } from '@/lib/types';
import { useDebounce } from '@/hooks/useDebounce';

/**
 * DEBOUNCED autocomplete:
 * - waits 300 ms after the last keystroke before calling the API,
 * - aborts the previous request when a new one starts (no race / no wasted work),
 * - keeps a small in-memory cache so going back to a previous term costs nothing.
 */
export default function SearchBox() {
  const router = useRouter();
  const pathname = usePathname();
  const params = useSearchParams();
  const [isPending, startTransition] = useTransition();

  const [term, setTerm] = useState(params.get('search') ?? '');
  const [suggestions, setSuggestions] = useState<PizzaSuggestion[]>([]);
  const [open, setOpen] = useState(false);
  const debounced = useDebounce(term.trim(), 300);
  const cache = useRef(new Map<string, PizzaSuggestion[]>());

  useEffect(() => {
    if (debounced.length < 2) {
      setSuggestions([]);
      return;
    }

    const cached = cache.current.get(debounced);
    if (cached) {
      setSuggestions(cached);
      return;
    }

    const controller = new AbortController();
    api<PizzaSuggestion[]>(`/api/pizzas/suggestions?term=${encodeURIComponent(debounced)}`, {
      signal: controller.signal,
      auth: false,
      timeoutMs: 3000,
    })
      .then((result) => {
        cache.current.set(debounced, result);
        setSuggestions(result);
      })
      .catch(() => {
        /* aborted or timed out → keep previous suggestions */
      });

    return () => controller.abort();
  }, [debounced]);

  const submit = (value: string) => {
    setOpen(false);
    const next = new URLSearchParams(params.toString());
    if (value) next.set('search', value);
    else next.delete('search');
    next.delete('page');
    // Transition keeps the current page interactive while the server renders the new results.
    startTransition(() => router.push(`${pathname}?${next.toString()}`));
  };

  return (
    <form
      className="search"
      role="search"
      onSubmit={(e) => {
        e.preventDefault();
        submit(term.trim());
      }}
    >
      <input
        type="search"
        value={term}
        placeholder="Search pizzas…"
        aria-label="Search pizzas"
        autoComplete="off"
        onChange={(e) => {
          setTerm(e.target.value);
          setOpen(true);
        }}
        onBlur={() => setTimeout(() => setOpen(false), 150)}
      />
      {isPending && <span className="spinner" aria-label="Searching" />}
      {open && suggestions.length > 0 && (
        <ul className="suggestions" role="listbox">
          {suggestions.map((s) => (
            <li key={s.id} role="option" aria-selected="false">
              <button
                type="button"
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => {
                  setTerm(s.name);
                  submit(s.name);
                }}
              >
                {s.name}
              </button>
            </li>
          ))}
        </ul>
      )}
    </form>
  );
}
