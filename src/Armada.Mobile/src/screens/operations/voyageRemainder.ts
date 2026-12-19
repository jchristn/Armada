import type { VoyageCancelResult } from 'armada-ai-client/types/models';
import type { Translate } from '@dashboard/lib/deploymentApprovalLabel';
import type { ConfirmRequest } from '../../components/app/useConfirm';

/** The most missions a dialog names, so that it fits a phone. The rest is a count. */
const NAMED_MISSIONS = 10;

/** What cancelling one or more voyages did not stop, with the names of the missions that go on, or null when everything stopped. */
export function voyageRemainder(t: Translate, ...results: (VoyageCancelResult | null | undefined)[]): string | null {
  const going = results.reduce((sum, result) => sum + (result?.continuingMissions ?? 0), 0);
  const left = results.reduce((sum, result) => sum + (result?.notCancelledMissions ?? 0), 0);
  const reason = results.find((result) => result?.firstNotCancelledReason)?.firstNotCancelledReason;
  const lines: string[] = [];
  if (going > 0) {
    const named = results.flatMap((result) => result?.continuing ?? []).slice(0, NAMED_MISSIONS);
    lines.push(t('{count, plural, one {One mission goes on, because it already runs, is in review or lands. Open it to cancel it too.} other {# missions go on, because they already run, are in review or land. Open one to cancel it too.}}', { count: going }));
    lines.push(...named.map((mission) => `- ${mission.title || mission.id}`));
    if (going > named.length) lines.push(t('{count, plural, one {And one more.} other {And # more.}}', { count: going - named.length }));
  }
  if (left > 0) lines.push([t('{count, plural, one {One waiting mission could not be cancelled. Try again.} other {# waiting missions could not be cancelled. Try again.}}', { count: left }), reason].filter(Boolean).join(' '));
  return lines.length > 0 ? lines.join('\n') : null;
}

/** After a cancel, a dialog that names the missions that go on. A toast would cut the names. */
export function tellRemainder(t: Translate, ask: (request: ConfirmRequest) => void, ...results: (VoyageCancelResult | null | undefined)[]): void {
  const left = voyageRemainder(t, ...results);
  if (left) ask({ title: t('Cancelled, but not everything stopped'), message: left, confirmLabel: t('Done'), tellOnly: true, onConfirm: () => undefined });
}
