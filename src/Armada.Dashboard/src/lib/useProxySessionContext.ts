import { useEffect, useState } from 'react';
import type { ProxySessionContext } from 'armada-ai-client';
import { readProxySessionContext } from './proxySession';

export function useProxySessionContext() {
  const [proxyContext, setProxyContext] = useState<ProxySessionContext | null>(null);

  useEffect(() => {
    let mounted = true;

    readProxySessionContext()
      .then((context) => {
        if (mounted) setProxyContext(context);
      })
      .catch(() => {
        if (mounted) setProxyContext(null);
      });

    return () => {
      mounted = false;
    };
  }, []);

  return proxyContext;
}
