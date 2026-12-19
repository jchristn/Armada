import { listReleaseApprovals } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ReleaseRun } from 'armada-ai-client/types/models';

/** The open question whether the push of a release is lost, or null. Only a release that is publishing can have one. */
export async function lostPushCard(run: Pick<ReleaseRun, 'releaseId' | 'stage' | 'state'> | null | undefined): Promise<string | null> {
  if (!run || run.stage !== 'Publish' || run.state === 'Completed' || run.state === 'Cancelled') return null;
  try {
    const open = await listAll(listReleaseApprovals);
    return (open.objects ?? []).find((card) => card.state === 'Open' && card.releaseId === run.releaseId && card.kind === 'LostPush')?.id ?? null;
  } catch {
    // Needs You shows the question too.
    return null;
  }
}
