import { useRouter, type Href } from 'expo-router';
import { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../auth/AuthContext';
import { authenticateBiometric } from '../auth/biometrics';
import { LEGACY_HOME, legacyPathWorks } from '../contract/legacyRoutes';
import { contractMode } from '../contract/serverContract';
import { useLocale } from '../i18n/LocaleContext';
import { useApprovals } from '../notifications/ApprovalsContext';
import { useNotifications } from '../notifications/NotificationContext';
import { approvalTargetFromPush, decideApproval } from '../approvals/actions';
import { canAct, pushText, type PushPayload } from './payload';
import { PushApprovalReviewSheet } from './PushApprovalReviewSheet';
import { usePush } from './PushContext';

export interface PushResponseHandlerProps {
  /** Device / biometric verification for profiles with biometric unlock; injectable for tests. */
  verify?: (prompt: string, cancel: string) => Promise<boolean>;
}

/**
 * Opens (and, for Deny, acts on) the notification the user tapped, once the app is signed in to the profile it came
 * from. Rendered only while the app shell is ready. Actions run only for pushes addressed to a device this app
 * registered with that profile; anything else only opens its (validated) link.
 *
 * Approve never decides from the notification: the lock-screen text is a short summary (a long command is cut), so
 * Approve opens the request's review sheet with the full command or arguments and the same controls as the
 * Needs You, and the user approves there. Deny stays one tap (refusing something is always safe), after the
 * profile's biometric check when it has one; the iOS action itself already required an unlocked device.
 */
export function PushResponseHandler({ verify = authenticateBiometric }: PushResponseHandlerProps) {
  const { pending, takePending } = usePush();
  const { activeProfile, contract } = useAuth();
  const legacy = contractMode(contract) === 'legacy';
  const { pushToast } = useNotifications();
  const { decide } = useApprovals();
  const { t } = useLocale();
  const router = useRouter();
  const busyRef = useRef(false);
  const [review, setReview] = useState<PushPayload | null>(null);
  const closeReview = useCallback(() => setReview(null), []);

  useEffect(() => {
    if (!pending || busyRef.current) return;
    if (pending.profileId && pending.profileId !== activeProfile?.id) return; // the provider is switching profiles
    const current = takePending();
    if (!current) return;
    busyRef.current = true;
    void (async () => {
      try {
        if (current.action === 'approve' && current.trusted && canAct(current.payload)) {
          router.push('/inbox' as Href);
          setReview(current.payload);
          return;
        }
        if (current.action === 'deny' && current.trusted && canAct(current.payload)) {
          const { payload } = current;
          const target = approvalTargetFromPush({ kind: payload.kind, entityId: payload.entityId, conversationId: payload.conversationId, url: payload.path });
          const verified = !activeProfile?.biometricUnlock || await verify(t('Confirm to deny'), t('Cancel')).catch(() => false);
          if (!verified) pushToast('warning', t('Not verified. Nothing was approved or denied.'), payload.path);
          else if (target && payload.entityId) {
            // The ledger says whether the answer arrived, and keeps it in Needs You until the person dismisses it.
            void decide({ kind: payload.kind, itemId: payload.entityId, title: pushText(t, payload) ?? t('Request'), path: payload.path, done: t('Denied.'), send: () => decideApproval(target, 'deny') });
          }
        }
        // A 1.x Admiral also sends pushes about screens that need 2.0: those open Needs You.
        const path = current.payload.path;
        if (path) router.push((legacy && !legacyPathWorks(path) ? LEGACY_HOME : path) as Href);
      } finally {
        busyRef.current = false;
      }
    })();
  }, [pending, takePending, activeProfile, legacy, verify, pushToast, decide, router, t]);

  return <PushApprovalReviewSheet payload={review} onClose={closeReview} />;
}
