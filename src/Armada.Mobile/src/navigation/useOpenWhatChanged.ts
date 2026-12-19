import { useRouter, type Href } from 'expo-router';
import { useEffect } from 'react';
import { getUpgradeReport } from 'armada-ai-client';
import { WHAT_CHANGED_PATH } from '@dashboard/lib/whatChanged';
import { useLegacyServer } from '../contract/legacy/server';
import { useAuth } from '../auth/AuthContext';

/** Opens What Changed at the first sign-in after an upgrade. The server remembers who saw it in which client. */
export function useOpenWhatChanged(): void {
  const { user, activeProfile } = useAuth();
  const router = useRouter();
  const legacy = useLegacyServer();
  const userId = user?.user?.id;
  const profileId = activeProfile?.id;
  useEffect(() => {
    if (!userId || legacy) return undefined;
    let mounted = true;
    getUpgradeReport('Mobile').then((page) => { if (mounted && page?.show) router.push(WHAT_CHANGED_PATH as Href); }).catch(() => undefined);
    return () => { mounted = false; };
  // The router object is stable; the check belongs to a sign-in, not to a navigation.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [userId, profileId, legacy]);
}
