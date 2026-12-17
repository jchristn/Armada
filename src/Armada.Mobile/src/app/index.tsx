import { Redirect, type Href } from 'expo-router';
import { useState } from 'react';
import { useAuth } from '../auth/AuthContext';
import { LEGACY_HOME, legacyPathWorks } from '../contract/legacyRoutes';
import { contractMode } from '../contract/serverContract';
import { takePendingLink } from '../navigation/pendingLink';

/**
 * Where the app lands once signed in. A deep link that arrived before the session was ready (a cold start from a
 * link or notification, or a link opened while signed out) wins; otherwise the app opens into Ask Armada
 * (archive/MOBILE_APP_PLAN.md design principle 1). The dashboard Home is /home.
 * An Admiral on 1.x opens into Needs You, because Ask Armada needs 2.0.
 */
export default function Index() {
  const { contract } = useAuth();
  const [target] = useState(() => {
    const link = takePendingLink();
    if (contractMode(contract) !== 'legacy') return link ?? '/ask';
    return link && legacyPathWorks(link) ? link : LEGACY_HOME;
  });
  return <Redirect href={target as Href} />;
}
