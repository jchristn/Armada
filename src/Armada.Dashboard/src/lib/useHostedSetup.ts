import { useEffect, useState } from 'react';
import { getHealth, listHarbors } from 'armada-ai-client';

const POLL_MS = 5000;

export interface HostedSetup {
  /** The server runs agents only on computers that its users connect through Harbor. */
  hosted: boolean;
  /** Hosted, and no computer is connected: a command line agent cannot run. */
  needsHarbor: boolean;
  /** Where the account's pages are, with the steps to connect a computer. */
  portalUrl: string | null;
}

/** What setup has to know about a hosted server. Asks again until a Harbor is connected. */
export function useHostedSetup(): HostedSetup {
  const [state, setState] = useState<HostedSetup>({ hosted: false, needsHarbor: false, portalUrl: null });
  useEffect(() => {
    let timer: ReturnType<typeof setTimeout> | undefined;
    let mounted = true;
    const look = async (portalUrl: string | null) => {
      const harbors = await listHarbors().catch(() => null);
      if (!mounted) return;
      // A list that could not be read says nothing about the computers.
      const connected = harbors === null || harbors.some((harbor) => harbor.enabled && (harbor.connectionStatus === 'Connected' || harbor.connectionStatus === 'Degraded'));
      setState({ hosted: true, needsHarbor: !connected, portalUrl });
      if (!connected || harbors === null) timer = setTimeout(() => void look(portalUrl), POLL_MS);
    };
    getHealth()
      .then((health) => {
        if (mounted && health?.HostedMode === true) return look(typeof health.PortalUrl === 'string' ? health.PortalUrl : null);
      })
      .catch(() => undefined);
    return () => {
      mounted = false;
      clearTimeout(timer);
    };
  }, []);
  return state;
}
