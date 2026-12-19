import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateScratchWorkspaces } from 'armada-ai-client';
import type { ScratchWorkspace } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { scratchHref } from '../../lib/workspaceKinds';

/** The way from a mission to the files in its scratch directory; nothing while there is no directory to open. */
export default function MissionScratchLink({ missionId, revision }: { missionId: string; revision?: string }) {
  const { t } = useLocale();
  const [scratch, setScratch] = useState<ScratchWorkspace | null>(null);
  useEffect(() => {
    let active = true;
    enumerateScratchWorkspaces({ missionId, status: 'Ready', maxResults: 1 }).then((page) => { if (active) setScratch(page.objects[0] ?? null); }).catch(() => { if (active) setScratch(null); });
    return () => { active = false; };
  }, [missionId, revision]);
  return scratch && <Link to={scratchHref(scratch.id)}>{t('Open its files')}</Link>;
}
