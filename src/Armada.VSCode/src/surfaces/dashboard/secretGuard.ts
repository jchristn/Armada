/*
 * A secret's value never reaches a webview: the dashboard pages run in one, so the extension does not send their
 * request to show a secret. The person opens the vault in the browser for that.
 */

/** Whether a request of a page would answer with the value of a secret (POST /api/v1/secrets/{id}/reveal). */
export function revealsSecret(path: string): boolean {
  let pathname: string;
  try {
    pathname = decodeURIComponent(new URL(path, 'http://armada.invalid').pathname);
  } catch {
    // An address that cannot be read is judged by its text.
    pathname = path;
  }
  return /\/secrets\/+.+\/reveal\/*(?:[?#].*)?$/i.test(pathname);
}
