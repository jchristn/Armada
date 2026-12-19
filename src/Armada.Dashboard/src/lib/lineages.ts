import type { GuardEvent, Lineage, LineageDetail, LineageMission, LineageOutcome, LineageRootKind } from 'armada-ai-client/types/models';

export const LINEAGES_PATH = '/activity?source=lineages';

export function lineageHref(id: string): string {
  return `/lineages/${encodeURIComponent(id)}`;
}

/** What started a piece of work, as catalog keys. */
export const ROOT_KIND_TEXT: Record<LineageRootKind, string> = {
  Person: 'A person asked for it', Objective: 'An objective', Schedule: 'A schedule', Trigger: 'A trigger', Peer: 'Another organization', Release: 'A release',
};

/** The name of a piece of work: what was asked, or what started it when no mission came of it. */
export function lineageTitle(lineage: Pick<Lineage, 'title' | 'rootKind'>, t: (key: string) => string): string {
  return lineage.title || t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind);
}

/** How a closed piece of work ended, as catalog keys. */
export const LINEAGE_OUTCOME_TEXT: Record<LineageOutcome, string> = {
  Landed: 'A change landed', Finished: 'Its missions finished', Failed: 'A mission failed', Talked: 'Answers only, no missions', Stopped: 'It was stopped',
};

/** The page of what started it, when it has one. */
export function rootHref(lineage: Pick<Lineage, 'rootKind' | 'rootReference'>): string | null {
  const reference = lineage.rootReference;
  if (!reference) return null;
  if (reference.startsWith('ath_')) return `/conversations/${encodeURIComponent(reference)}`;
  if (reference.startsWith('obj_')) return `/objectives/${encodeURIComponent(reference)}`;
  if (reference.startsWith('sor_')) return `/standing-orders/${encodeURIComponent(reference)}`;
  if (reference.startsWith('trg_')) return `/triggers/${encodeURIComponent(reference)}`;
  if (reference.startsWith('rel_')) return `/releases/${encodeURIComponent(reference)}`;
  return reference.startsWith('vyg_') ? `/voyages/${encodeURIComponent(reference)}` : null;
}

export type LineageStep =
  | { kind: 'started'; utc: string; key: string }
  | { kind: 'closed'; utc: string; key: string }
  | { kind: 'mission'; utc: string; key: string; mission: LineageMission }
  | { kind: 'caused'; utc: string; key: string; lineage: Lineage }
  | { kind: 'guard'; utc: string; key: string; event: GuardEvent };

/** Everything a piece of work did, oldest first. */
export function lineageSteps(detail: LineageDetail): LineageStep[] {
  const { lineage } = detail;
  const steps: LineageStep[] = [
    { kind: 'started', utc: lineage.createdUtc, key: 'started' },
    ...detail.missions.map((mission): LineageStep => ({ kind: 'mission', utc: mission.createdUtc, key: mission.id, mission })),
    ...detail.caused.map((caused): LineageStep => ({ kind: 'caused', utc: caused.createdUtc, key: caused.id, lineage: caused })),
    ...detail.guardEvents.map((event): LineageStep => ({ kind: 'guard', utc: event.createdUtc, key: event.id, event })),
  ];
  if (lineage.closedUtc) steps.push({ kind: 'closed', utc: lineage.closedUtc, key: 'closed' });
  return steps.sort((a, b) => Date.parse(a.utc) - Date.parse(b.utc));
}
