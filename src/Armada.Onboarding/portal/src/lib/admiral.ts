/** Default Harbor link path on the Admiral's REST port (`harbor.linkPath`, docs/HARBOR.md). */
export const HARBOR_LINK_PATH = '/v1.0/harbor/connect';

function trimSlash(url: string): string {
  return url.replace(/\/+$/, '');
}

/**
 * The Harbor `ServerLinkUrl` for an Admiral URL: `https://host` becomes `wss://host/v1.0/harbor/connect` and
 * `http://host:7890` becomes `ws://host:7890/v1.0/harbor/connect`. Returns null for an empty or invalid URL.
 */
export function harborLinkUrl(admiralUrl: string | null | undefined): string | null {
  if (!admiralUrl) return null;
  let parsed: URL;
  try {
    parsed = new URL(admiralUrl);
  } catch {
    return null;
  }
  if (parsed.protocol !== 'https:' && parsed.protocol !== 'http:') return null;
  const scheme = parsed.protocol === 'https:' ? 'wss:' : 'ws:';
  return `${scheme}//${parsed.host}${trimSlash(parsed.pathname)}${HARBOR_LINK_PATH}`;
}

/** The dashboard URL of an Admiral (`<AdmiralUrl>/dashboard`). */
export function dashboardUrl(admiralUrl: string | null | undefined): string | null {
  if (!admiralUrl) return null;
  return `${trimSlash(admiralUrl)}/dashboard`;
}
