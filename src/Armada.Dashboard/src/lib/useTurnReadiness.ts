import { useEffect, useState } from 'react';
import { getExecutiveReadiness } from 'armada-ai-client';
import type { TurnReadiness } from 'armada-ai-client/types/models';
import { READINESS_POLL_MS } from './turnReadiness';

/** Whether an employee can answer the person now. Asked again while it cannot, and when `trigger` changes. Null while unknown. */
export function useTurnReadiness(employeeId: string | null | undefined, captainId: string | null | undefined, trigger: unknown): TurnReadiness | null {
  const key = `${employeeId ?? ''} ${captainId ?? ''}`;
  const [known, setKnown] = useState<{ key: string; readiness: TurnReadiness } | null>(null);
  const readiness = known?.key === key ? known.readiness : null;
  const waiting = !!readiness && readiness.state !== 'Ready';

  useEffect(() => {
    if (!employeeId) return undefined;
    let active = true;
    const read = () => {
      getExecutiveReadiness(employeeId, captainId).then(
        (found) => { if (active && found) setKnown({ key, readiness: found }); },
        () => { if (active) setKnown(null); },
      );
    };
    read();
    const timer = waiting ? setInterval(read, READINESS_POLL_MS) : null;
    return () => { active = false; if (timer) clearInterval(timer); };
  }, [key, employeeId, captainId, trigger, waiting]);

  return readiness;
}
