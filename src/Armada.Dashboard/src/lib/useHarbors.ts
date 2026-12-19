import { useCallback, useEffect, useState } from 'react';
import { listHarbors } from 'armada-ai-client';
import type { Harbor } from 'armada-ai-client/types/models';

/** The Harbors the viewer may see, and the name of one by its id. Without a name the id is shown. */
export function useHarbors(): { harbors: Harbor[]; harborName: (id: string) => string } {
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  useEffect(() => {
    let active = true;
    listHarbors().then((rows) => { if (active) setHarbors(rows); }).catch(() => undefined);
    return () => { active = false; };
  }, []);
  return { harbors, harborName: useCallback((id: string) => harbors.find((harbor) => harbor.id === id)?.name ?? id, [harbors]) };
}
