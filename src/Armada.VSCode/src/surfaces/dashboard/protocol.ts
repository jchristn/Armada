/*
 * Messages between a dashboard page tab (the dashboard's own React pages running in a webview, webview/dashboard) and
 * the extension host. The webview cannot reach the Admiral itself (no credential, and the Admiral does not answer
 * cross-origin requests), so every HTTP request and the live event stream go through the host, which sends them
 * with the extension's connection. Pure, shared by both sides.
 */

import { linkedQuestionSet } from '@dashboard/lib/conversationQuestions';

/** The origin the webview's API client is pointed at; the host replaces it with the connected Admiral. */
export const BRIDGE_ORIGIN = 'https://armada.vscode.invalid';

/** The session token the webview's AuthProvider is given. The host drops it and adds the real credential. */
export const BRIDGE_TOKEN = 'vscode-bridge';

/** What the host tells a new page through the HTML (data-armada-init). */
export interface DashboardInit {
  /** The dashboard route to show first ("/activity?source=requests"). */
  path: string;
  /** Router state for the first route (a dispatch prefill, for example). */
  state?: unknown;
  /** The browser dashboard's base URL, for Open in Browser. */
  dashboardUrl: string;
  /** Whether the host is connected (an unconnected page shows a prompt instead). */
  connected: boolean;
  /** The extension's display language (armada.language, or VS Code's when "auto"), which the page uses too. */
  locale?: string;
}

/** One HTTP header. */
export type HeaderPair = [string, string];

/** Webview to host. */
export type WebviewMessage =
  | { type: 'ready' }
  | { type: 'fetch'; id: number; path: string; method: string; headers: HeaderPair[]; body?: string }
  | { type: 'abort'; id: number }
  | { type: 'location'; path: string; title: string }
  | { type: 'openExternal'; url: string }
  | { type: 'openPage'; path: string }
  | { type: 'openInBrowser'; path: string }
  | { type: 'saveFile'; filename: string; base64: string }
  | { type: 'command'; command: string; args?: unknown[] }
  | { type: 'error'; message: string }
  | { type: 'snapshot'; path: string; charts: number; tables: number; cards: number; text: number; message?: string };

/** Host to webview. */
export type HostMessage =
  | { type: 'fetchResult'; id: number; status: number; statusText: string; headers: HeaderPair[]; body: string }
  | { type: 'fetchError'; id: number; message: string }
  | { type: 'event'; data: unknown }
  | { type: 'socket'; connected: boolean }
  | { type: 'navigate'; path: string; state?: unknown }
  | { type: 'reload' }
  /**
   * Drives a page for screenshots and tests: scroll to a position or an element, click the element with a text, or
   * choose `value` in the first matching select that offers it.
   */
  | { type: 'automation'; action: 'scroll' | 'click' | 'select'; selector?: string; text?: string; y?: number; value?: string };

/** A command the host runs in place of showing a page. */
export interface HostRoute {
  command: string;
  args: unknown[];
}

/** The command that opens the chat with an executive: args are the executive id (or null) and a prompt (or null). */
export const OPEN_EXECUTIVE_COMMAND = 'armada.executive.open';

/** The command that opens a conversation in the chat: the args are its id and, to open it at a card, the id of a question set. */
export const OPEN_CONVERSATION_COMMAND = 'armada.conversations.open';

/** The command that opens an artifact in an editor tab: the arg is its id. */
export const OPEN_ARTIFACT_COMMAND = 'armada.artifact.open';

/**
 * Routes the host handles itself instead of the page: an artifact (/artifacts/{id}) opens in an editor tab, and talking to an executive and its conversations have their own
 * view in VS Code. /executives (the last executive, or ?executive=), /executives/{id} without a tab or with
 * ?tab=conversations, /conversations/{id} (?question= opens it at the card of a question set), and the retired /ask and /ask/{id} (?prompt= is kept and only fills the
 * composer). An executive's desk and members, and /executives/new, stay pages.
 */
export function hostHandledRoute(path: string): HostRoute | undefined {
  const [pathname, search = ''] = path.split('?', 2);
  const query = new URLSearchParams(search);
  const prompt = query.get('prompt');
  const conversation = /^\/(?:ask|conversations)\/([^/]+)\/?$/.exec(pathname);
  const question = linkedQuestionSet(search);
  if (conversation) return { command: OPEN_CONVERSATION_COMMAND, args: [decodeURIComponent(conversation[1]), ...(question ? [question] : [])] };
  const artifact = /^\/artifacts\/([^/]+)\/?$/.exec(pathname);
  if (artifact) return { command: OPEN_ARTIFACT_COMMAND, args: [decodeURIComponent(artifact[1])] };
  if (pathname === '/ask' || pathname === '/ask/' || pathname === '/executives' || pathname === '/executives/') {
    return { command: OPEN_EXECUTIVE_COMMAND, args: [query.get('executive'), prompt] };
  }
  const executive = /^\/executives\/([^/]+)\/?$/.exec(pathname);
  if (executive && executive[1] !== 'new') {
    const tab = query.get('tab');
    if (!tab || tab === 'conversations') return { command: OPEN_EXECUTIVE_COMMAND, args: [decodeURIComponent(executive[1]), prompt] };
  }
  return undefined;
}

/** Narrows an unknown webview message. */
export function isWebviewMessage(value: unknown): value is WebviewMessage {
  return !!value && typeof value === 'object' && typeof (value as { type?: unknown }).type === 'string';
}
