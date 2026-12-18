import { useCallback, useEffect, useState } from 'react';
import { listHarbors, listRuntimeLogins } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { Harbor, RuntimeLogin } from 'armada-ai-client/types/models';

/** Every login and Harbor the caller can see, for pickers (Login field, employee Login matcher, Captains filter). */
export interface RuntimeLoginOptions {
  logins: RuntimeLogin[];
  harbors: Harbor[];
  loading: boolean;
  /** True when the logins could not be read (older server or no access); pickers then offer only the host default. */
  failed: boolean;
  reload: () => Promise<void>;
}

export function useRuntimeLoginOptions(enabled = true): RuntimeLoginOptions {
  const [logins, setLogins] = useState<RuntimeLogin[]>([]);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [loading, setLoading] = useState(enabled);
  const [failed, setFailed] = useState(false);

  const reload = useCallback(async () => {
    setLoading(true);
    try {
      const result = await fetchAllPages((page) => listRuntimeLogins({ ...page, sortBy: 'Name' }), { maxPages: 20 });
      setLogins(result.objects ?? []);
      setFailed(false);
    } catch {
      setLogins([]);
      setFailed(true);
    }
    try {
      setHarbors((await listHarbors()) ?? []);
    } catch {
      setHarbors([]);
    }
    setLoading(false);
  }, []);

  useEffect(() => {
    if (enabled) void reload();
  }, [enabled, reload]);

  return { logins, harbors, loading, failed, reload };
}
