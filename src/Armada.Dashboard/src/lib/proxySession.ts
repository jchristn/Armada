import { getProxySessionContext, type ProxySessionContext } from 'armada-ai-client';

/** The meta element the remote-access Proxy puts in the dashboard's index (Armada.Proxy DashboardIndexMark). */
export const PROXY_MARK_SELECTOR = 'meta[name="armada-proxy"]';

/** The part of a page's document that servedByProxy reads; the phone and the VS Code extension have no document. */
interface MarkedPage {
  querySelector(selector: string): unknown;
}

/** True when the remote-access Proxy served this page. An Admiral that serves the dashboard itself has no proxy session. */
export function servedByProxy(): boolean {
  const page = (globalThis as { document?: MarkedPage }).document;
  return !!page?.querySelector(PROXY_MARK_SELECTOR);
}

/**
 * The proxy session of this page, or null without asking when an Admiral served it. The phone has no served page and
 * passes `onlyWhenServedByProxy` false, so it always asks the server it is connected to.
 */
export function readProxySessionContext(onlyWhenServedByProxy = true): Promise<ProxySessionContext | null> {
  return !onlyWhenServedByProxy || servedByProxy() ? getProxySessionContext() : Promise.resolve(null);
}
