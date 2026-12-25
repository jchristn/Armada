import { useEffect, useState } from 'react';
import type { ProxySessionContext } from 'armada-ai-client';
import { readProxySessionContext } from './proxySession';

/** The proxy session; see readProxySessionContext for `onlyWhenServedByProxy`. */
export function useProxySessionContext(onlyWhenServedByProxy = true) {
  const [proxyContext, setProxyContext] = useState<ProxySessionContext | null>(null);

  useEffect(() => {
    let mounted = true;

    readProxySessionContext(onlyWhenServedByProxy)
      .then((context) => {
        if (mounted) setProxyContext(context);
      })
      .catch(() => {
        if (mounted) setProxyContext(null);
      });

    return () => {
      mounted = false;
    };
  }, [onlyWhenServedByProxy]);

  return proxyContext;
}
