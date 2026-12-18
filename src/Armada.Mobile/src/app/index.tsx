import { Redirect, type Href } from 'expo-router';
import { useState } from 'react';
import { useAuth } from '../auth/AuthContext';
import { LEGACY_HOME, legacyPathWorks } from '../contract/legacyRoutes';
import { contractMode } from '../contract/serverContract';
import { takePendingLink } from '../navigation/pendingLink';

/**
 * Where the app lands once signed in. A deep link that arrived before the session was ready (a cold start from a
 * link or notification, or a link opened while signed out) wins; otherwise the app opens into the executives.
 * The dashboard Home is /home.
 * An Admiral on 1.x opens into Needs You, because the executives need 2.0.
 */
export default function Index() {
  const { contract } = useAuth();
  const [target] = useState(() => {
    const link = takePendingLink();
    if (contractMode(contract) !== 'legacy') return link ?? '/executives';
    return link && legacyPathWorks(link) ? link : LEGACY_HOME;
  });
  return <Redirect href={target as Href} />;
}
