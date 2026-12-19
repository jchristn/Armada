import { useEffect, useState } from 'react';
import { getDispute } from 'armada-ai-client';
import type { Dispute } from 'armada-ai-client/types/models';

/** The disputes of the findings on screen, by finding id. `revision` changes when they have to be read again. */
export function useDisputes(findingIds: readonly string[], revision = ''): Map<string, Dispute> {
  const [disputes, setDisputes] = useState<Map<string, Dispute>>(new Map());
  const key = [...findingIds].sort().join('|');
  useEffect(() => {
    let active = true;
    const ids = key.split('|').filter(Boolean);
    if (ids.length === 0) { setDisputes((current) => (current.size === 0 ? current : new Map())); return undefined; }
    void Promise.all(ids.map((id) => getDispute(id).catch(() => null))).then((found) => {
      if (active) setDisputes(new Map(found.filter((dispute): dispute is Dispute => !!dispute).map((dispute) => [dispute.id, dispute])));
    });
    return () => { active = false; };
  }, [key, revision]);
  return disputes;
}
