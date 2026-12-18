/** The dashboard URL for an app path on the active server ('/home' is the dashboard root). */
export function dashboardUrlFor(serverUrl: string, appPath: string): string {
  const path = appPath === '/home' ? '/' : appPath;
  return `${serverUrl}/dashboard${path}`;
}
