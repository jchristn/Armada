import { useCallback, useEffect, useState } from 'react';
import { enumerateAuthority } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityItem } from 'armada-ai-client/types/models';

/** The authority items of the employees on screen, by item id. */
export function useAuthorityItems(employeeIds: readonly (string | null)[]): { items: AuthorityItem[]; itemOf: (id: string) => AuthorityItem | null; reload: () => void } {
  const [items, setItems] = useState<Record<string, AuthorityItem>>({});
  const [version, setVersion] = useState(0);
  const key = [...new Set(employeeIds.filter((id): id is string => !!id))].sort().join('|');
  useEffect(() => {
    let active = true;
    for (const id of key.split('|').filter(Boolean)) {
      listAll((page) => enumerateAuthority(id, page))
        .then((all) => { if (active) setItems((current) => ({ ...current, ...Object.fromEntries(all.objects.map((item) => [item.id, item])) })); })
        .catch(() => undefined);
    }
    return () => { active = false; };
  }, [key, version]);
  return { items: Object.values(items), itemOf: (id) => items[id] ?? null, reload: useCallback(() => setVersion((current) => current + 1), []) };
}
