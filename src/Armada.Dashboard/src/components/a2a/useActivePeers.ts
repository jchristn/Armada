import { useCallback, useEffect, useState } from 'react';
import type { A2APeer } from 'armada-ai-client/types/models';
import { listActivePeers } from '../../lib/exposure';
import { useLiveRefresh } from '../../lib/useLiveRefresh';

/** The tenant's active peers: undefined while they load, null when they could not be read. */
export function useActivePeers(): A2APeer[] | null | undefined {
  const [peers, setPeers] = useState<A2APeer[] | null | undefined>(undefined);
  const load = useCallback(() => { listActivePeers().then(setPeers).catch(() => setPeers(null)); }, []);
  useEffect(() => { load(); }, [load]);
  useLiveRefresh(['peer.'], load);
  return peers;
}
