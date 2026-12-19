import type { VoyageCancelResult } from 'armada-ai-client/types/models';
import type { Translate } from '@dashboard/lib/deploymentApprovalLabel';

/** What cancelling a voyage did not stop, with the names of the missions that go on, or null when everything stopped. */
export function voyageRemainder(t: Translate, result: VoyageCancelResult | null | undefined): string | null {
  const going = result?.continuingMissions ?? 0;
  const left = result?.notCancelledMissions ?? 0;
  const lines: string[] = [];
  if (going > 0) {
    const named = result?.continuing ?? [];
    lines.push(t('{count, plural, one {One mission goes on, because it already runs, is in review or lands. Open it to cancel it too.} other {# missions go on, because they already run, are in review or land. Open one to cancel it too.}}', { count: going }));
    lines.push(...named.map((mission) => `- ${mission.title || mission.id}`));
    if (going > named.length) lines.push(t('{count, plural, one {And one more.} other {And # more.}}', { count: going - named.length }));
  }
  if (left > 0) lines.push([t('{count, plural, one {One waiting mission could not be cancelled. Try again.} other {# waiting missions could not be cancelled. Try again.}}', { count: left }), result?.firstNotCancelledReason].filter(Boolean).join(' '));
  return lines.length > 0 ? lines.join('\n') : null;
}
