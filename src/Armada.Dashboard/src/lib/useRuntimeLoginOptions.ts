import { useCallback, useEffect, useState } from 'react';
import { listHarbors, listRuntimeLogins } from '../api/client';
import { fetchAllPages } from '../api/paging';
import type { Harbor, RuntimeLogin } from '../types/models';

/** Every login and Harbor the caller can see, for pickers (Login field, persona Login matcher, Captains filter). */
export interface RuntimeLoginOptions {
  logins: RuntimeLogin[];
  harbors: Harbor[];
  loading: boolean;
  /** True when the logins could not be read (older server or no access); pickers then offer only the host default. */
  failed: boolean;
  harborsFailed?: boolean;
  reload: () => Promise<void>;
}

export function useRuntimeLoginOptions(enabled = true): RuntimeLoginOptions {
  const [logins, setLogins] = useState<RuntimeLogin[]>([]);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [loading, setLoading] = useState(enabled);
  const [harborsFailed, setHarborsFailed] = useState(false);
  const [failed, setFailed] = useState(false);

  const reload = useCallback(async () => {
    setLoading(true);
    try {
      const result = await fetchAllPages((pageNumber, pageSize) => listRuntimeLogins({ pageNumber, pageSize, sortBy: 'Name' }), { maxPages: 20 });
      setLogins(result.objects ?? []);
      setFailed(false);
    } catch {
      setLogins([]);
      setFailed(true);
    }
    try {
      setHarbors((await listHarbors()) ?? []);
      setHarborsFailed(false);
    } catch {
      setHarborsFailed(true);
    }
    setLoading(false);
  }, []);

  useEffect(() => {
    if (enabled) void reload();
  }, [enabled, reload]);

  return { logins, harbors, loading, failed, harborsFailed, reload };
}
