import type { ToolServer, ToolServerEffectClass, ToolServerHealth, ToolServerRequest, ToolServerTransport } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';

// Tool servers: MCP servers that employees may use besides Armada's own tools. The words for them, the form of one and what
// a grant means for the runs of an employee. Shared by the clients. Pure; every string is an English catalog key.

export const TOOL_SERVERS_PATH = '/configuration?tab=tool-servers';

/** The page of one tool server. */
export function toolServerHref(id: string): string {
  return `/tool-servers/${encodeURIComponent(id)}`;
}

export const TOOL_SERVER_TRANSPORTS: readonly ToolServerTransport[] = ['Stdio', 'Http'];
export const TOOL_SERVER_EFFECTS: readonly ToolServerEffectClass[] = ['ReadOnly', 'Writes', 'Outward'];

export const TOOL_SERVER_TRANSPORT_TEXT: Record<ToolServerTransport, string> = { Stdio: 'A program on the machine', Http: 'A web address' };

export const TOOL_SERVER_EFFECT_TEXT: Record<ToolServerEffectClass, string> = { ReadOnly: 'Only reads', Writes: 'Writes', Outward: 'Reaches outside' };

export const TOOL_SERVER_EFFECT_HELP_TEXT: Record<ToolServerEffectClass, string> = {
  ReadOnly: 'Its tools look things up and change nothing.',
  Writes: 'Its tools change files, records or settings.',
  Outward: 'Its tools reach people or systems outside, for example by sending a message.',
};

export const TOOL_SERVER_EFFECT_TONE: Record<ToolServerEffectClass, BadgeTone> = { ReadOnly: 'info', Writes: 'warning', Outward: 'warning' };

export const TOOL_SERVER_HEALTH_TEXT: Record<ToolServerHealth, string> = { Unknown: 'Never tested', Healthy: 'Works', Unhealthy: 'Does not work', NotProbed: 'Cannot be tested from here' };

export const TOOL_SERVER_HEALTH_BADGE: Record<ToolServerHealth, { tone: BadgeTone; icon: BadgeIcon }> = {
  Unknown: { tone: 'pending', icon: 'clock' }, Healthy: { tone: 'success', icon: 'check' }, Unhealthy: { tone: 'failed', icon: 'x' }, NotProbed: { tone: 'skipped', icon: 'info' },
};

/** The host name of the Admiral in a tool server's hosts. */
export const ADMIRAL_HOST = 'admiral';

/** What is wrong with a name, as a catalog key, or null. */
export function toolServerNameError(name: string): string | null {
  const text = name.trim();
  if (!text) return 'Give it a name.';
  if (text.length > 64) return 'A name has at most 64 characters.';
  if (!/^[A-Za-z0-9_-]+$/.test(text)) return 'Use letters, digits, hyphens and underscores only.';
  if (/armada/i.test(text)) return 'A name may not contain "armada". Armada\'s own tools use it.';
  return null;
}

/** An environment variable or a header, and the vault secret it takes its value from. */
export interface ToolServerSecretDraft { name: string; secret: string }

/** What a person types for a tool server. */
export interface ToolServerDraft {
  name: string;
  description: string;
  transport: ToolServerTransport;
  command: string;
  /** One argument in each line. */
  argumentsText: string;
  url: string;
  secrets: ToolServerSecretDraft[];
  /** One tool in each line; empty allows every tool. */
  allowedToolsText: string;
  hosts: string[];
  /** Empty until a person says what its tools do: Armada cannot know. */
  effectClass: ToolServerEffectClass | '';
}

const lines = (text: string) => text.split(/\r?\n/).map((line) => line.trim()).filter(Boolean);

/** The draft of a stored server, or an empty one. */
export function toolServerDraft(server?: ToolServer | null): ToolServerDraft {
  const secrets = (server?.transport === 'Http' ? server?.headers : server?.environment) ?? [];
  return {
    name: server?.name ?? '', description: server?.description ?? '', transport: server?.transport ?? 'Stdio', command: server?.command ?? '', argumentsText: (server?.arguments ?? []).join('\n'),
    url: server?.url ?? '', secrets: secrets.map(({ name, secret }) => ({ name, secret })), allowedToolsText: (server?.allowedTools ?? []).join('\n'),
    hosts: server?.hosts?.length ? [...server.hosts] : [ADMIRAL_HOST], effectClass: server?.effectClass ?? '',
  };
}

/** The first problem of a draft as a catalog key, or null. */
export function toolServerDraftError(draft: ToolServerDraft): string | null {
  const name = toolServerNameError(draft.name);
  if (name) return name;
  if (draft.transport === 'Stdio' && !draft.command.trim()) return 'Type the command that starts it.';
  if (draft.transport === 'Http' && !/^https?:\/\/\S+$/i.test(draft.url.trim())) return 'Type an address that starts with http:// or https://.';
  if (!draft.effectClass) return 'Say what its tools do.';
  if (draft.secrets.some((entry) => !entry.name.trim() || !entry.secret)) return 'Each secret needs a name and a choice from the vault.';
  if (draft.hosts.length === 0) return 'Choose at least one machine.';
  return null;
}

/** What saving a draft sends. The fields of the other transport are emptied, so a changed server keeps nothing stale. */
export function toolServerRequest(draft: ToolServerDraft): ToolServerRequest {
  const secrets = draft.secrets.map((entry) => ({ name: entry.name.trim(), secret: entry.secret }));
  const stdio = draft.transport === 'Stdio';
  return {
    name: draft.name.trim(), description: draft.description.trim(), transport: draft.transport, hosts: draft.hosts, allowedTools: lines(draft.allowedToolsText),
    ...(draft.effectClass ? { effectClass: draft.effectClass } : {}),
    ...(stdio ? { command: draft.command.trim(), arguments: argumentLines(draft.argumentsText), environment: secrets } : { url: draft.url.trim(), headers: secrets }),
  };
}

/** Arguments keep their inner spaces: each line is one argument. */
function argumentLines(text: string): string[] {
  return text.split(/\r?\n/).filter((line) => line !== '');
}

/** Whether a server has no effect in a shadow run or a comparison: Armada leaves it out of those. */
export function refusedInShadowRuns(effectClass: ToolServerEffectClass): boolean {
  return effectClass !== 'ReadOnly';
}

/** What a person should know before an employee gets a server, as catalog keys, the most important first. */
export function grantNotes(server: Pick<ToolServer, 'effectClass' | 'environment' | 'headers' | 'hosts' | 'health'>): string[] {
  const notes: string[] = [];
  if ((server.environment?.length ?? 0) + (server.headers?.length ?? 0) > 0) notes.push('It needs a secret. Give the employee that secret for this tool server in the vault, or its runs start without the server.');
  if (server.hosts.length > 0 && !server.hosts.includes(ADMIRAL_HOST)) notes.push('It is not allowed on the Admiral\'s machine, and Armada does not send tool servers to a Harbor yet. Runs start without it.');
  if (refusedInShadowRuns(server.effectClass)) {
    notes.push('Shadow runs start without it, because a shadow run must not change anything. Such a run can do worse for that reason alone.');
    notes.push(server.effectClass === 'Outward' ? 'In every other run an employee can reach people or systems outside, and nobody is asked first.' : 'In every other run an employee can change things with it, and nobody is asked first.');
  }
  if (server.health === 'Unhealthy') notes.push('The last test failed, so it may not start.');
  return notes;
}
