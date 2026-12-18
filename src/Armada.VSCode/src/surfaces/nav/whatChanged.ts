/*
 * What Changed after an upgrade (AG-2.31): the first connection of a person in VS Code after the Admiral was upgraded
 * opens the page by itself, once. The page (the dashboard's, in a tab) records that it was seen in VS Code, and it stays
 * under Settings.
 */

import type { CredentialClient, UpgradeReportPage } from 'armada-ai-client/types/models';
import { getUpgradeReport } from 'armada-ai-client';

/** The route of the page. */
export const WHAT_CHANGED_ROUTE = '/server?tab=what-changed';

/** The client VS Code names to the Admiral, so the page opens once here and once in each other client. */
export const VSCODE_CLIENT: CredentialClient = 'VSCode';

/**
 * Opens What Changed when the Admiral says this person has not seen it in VS Code. A failure to read it is no error.
 * @returns True when the page was opened.
 */
export async function openWhatChangedOnce(open: (route: string) => unknown, read: (client: CredentialClient) => Promise<UpgradeReportPage> = getUpgradeReport): Promise<boolean> {
  try {
    const page = await read(VSCODE_CLIENT);
    if (!page?.show) return false;
    await open(WHAT_CHANGED_ROUTE);
    return true;
  } catch {
    return false;
  }
}
