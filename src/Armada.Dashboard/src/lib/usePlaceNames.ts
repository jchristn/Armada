import { useEffect, useState } from 'react';
import { listFleets, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityScope } from 'armada-ai-client/types/models';

/** The name of the fleet or vessel that a permission reaches. Nothing is read until a scope names one. */
export function usePlaceNames(scopes: readonly AuthorityScope[]): (scope: AuthorityScope) => string | undefined {
  const [names, setNames] = useState<Record<string, string>>({});
  const named = (kind: string) => scopes.some((scope) => scope.kind === kind && scope.value !== '*');
  const fleets = named('Fleet');
  const vessels = named('Vessel');
  useEffect(() => {
    let active = true;
    const add = (rows: { id: string; name: string }[]) => { if (active) setNames((current) => ({ ...current, ...Object.fromEntries(rows.map((row) => [row.id, row.name])) })); };
    // Without a name the id is shown.
    if (fleets) listAll(listFleets).then((page) => add(page.objects)).catch(() => undefined);
    if (vessels) listAll(listVessels).then((page) => add(page.objects)).catch(() => undefined);
    return () => { active = false; };
  }, [fleets, vessels]);
  return (scope) => names[scope.value];
}
