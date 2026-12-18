import { createFreeze, enumerateFreezes, releaseFreeze } from 'armada-ai-client';
import type { Freeze, FreezeDetail } from 'armada-ai-client/types/models';

/** The active freezes that hold all of the caller's work: those of the tenant and of the server. */
export async function activeWorkFreezes(): Promise<Freeze[]> {
  const page = await enumerateFreezes({ status: 'Active', maxResults: 100 });
  return page.objects.filter((freeze) => freeze.scope === 'Tenant' || freeze.scope === 'Server');
}

/** Stop all running work and hold the rest until the freeze is released. */
export function stopAllWork(reason: string): Promise<FreezeDetail> {
  return createFreeze({ scope: 'Tenant', cancel: true, reason });
}

/** Release the freezes, so that the work they hold starts again. */
export async function releaseWorkFreezes(freezes: Freeze[]): Promise<void> {
  for (const freeze of freezes) await releaseFreeze(freeze.id);
}
