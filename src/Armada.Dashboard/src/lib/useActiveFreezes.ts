import { useCallback, useEffect, useState } from 'react';
import { enumerateFreezes } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Freeze } from 'armada-ai-client/types/models';
import { FREEZE_EVENT_PREFIX } from './freezes';
import { useLiveRefresh } from './useLiveRefresh';

/** The freezes in force, kept current. Empty while they are not known, or for a viewer who may not read them. */
export function useActiveFreezes(): Freeze[] {
  const [freezes, setFreezes] = useState<Freeze[]>([]);
  const load = useCallback(() => {
    listAll(enumerateFreezes, { status: 'Active' as const }).then((page) => setFreezes(page.objects)).catch(() => setFreezes([]));
  }, []);
  useEffect(() => { load(); }, [load]);
  useLiveRefresh([FREEZE_EVENT_PREFIX], load);
  return freezes;
}
