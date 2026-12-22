import { getProxySessionContext, type ProxySessionContext } from 'armada-ai-client';

/** The meta element the remote-access Proxy puts in the dashboard's index (Armada.Proxy DashboardIndexMark). */
export const PROXY_MARK_SELECTOR = 'meta[name="armada-proxy"]';

/** True when the remote-access Proxy served this page. An Admiral that serves the dashboard itself has no proxy session. */
export function servedByProxy(): boolean {
  return typeof document !== 'undefined' && !!document.querySelector(PROXY_MARK_SELECTOR);
}

/** The proxy session of this page, or null without asking when an Admiral served it. */
export function readProxySessionContext(): Promise<ProxySessionContext | null> {
  return servedByProxy() ? getProxySessionContext() : Promise.resolve(null);
}
