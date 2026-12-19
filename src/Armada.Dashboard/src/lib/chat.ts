import type { ChatConnection, ChatConnectionRequest, ChatLink, ChatLinkKind, ChatLinkRequest, ChatListen, ChatPost, ChatPosters, ChatProvider, ChatShow } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';

// Slack and Microsoft Teams: the words for a connection and a linked channel, what is wrong and what to do, and the forms.
// Shared by the clients. Pure; every string is an English catalog key.

export const CHAT_PATH = '/server?tab=chat';

export function chatConnectionHref(id: string): string {
  return `/chat/connections/${encodeURIComponent(id)}`;
}

/** The page that sets up a new connection. */
export function chatSetupHref(provider: ChatProvider): string {
  return `/chat/connections/new?provider=${provider}`;
}

/** Proper names: the same in every language. */
export const CHAT_PROVIDER_TEXT: Record<ChatProvider, string> = { Slack: 'Slack', Teams: 'Microsoft Teams' };

/** The id that stands for direct messages to the app. */
export const DIRECT_CHANNEL = 'direct';

// ---- Setting up Slack

const SLACK_SCOPES = ['app_mentions:read', 'channels:history', 'channels:read', 'chat:write', 'chat:write.customize', 'groups:history', 'groups:read', 'im:history'];
const SLACK_EVENTS = ['app_mention', 'message.channels', 'message.groups', 'message.im'];

/** The description of the Slack app that Armada needs, which Slack creates the app from. */
export function slackManifest(): string {
  return JSON.stringify({
    display_information: { name: 'Armada', description: 'Talk to your Armada executives and follow what your employees do.' },
    features: {
      app_home: { home_tab_enabled: false, messages_tab_enabled: true, messages_tab_read_only_enabled: false },
      bot_user: { display_name: 'Armada', always_online: false },
    },
    oauth_config: { scopes: { bot: SLACK_SCOPES } },
    settings: { event_subscriptions: { bot_events: SLACK_EVENTS }, org_deploy_enabled: false, socket_mode_enabled: true, token_rotation_enabled: false },
  }, null, 2);
}

/** Slack's page for a new app, with the manifest filled in. */
export function slackCreateUrl(): string {
  return `https://api.slack.com/apps?new_app=1&manifest_json=${encodeURIComponent(JSON.stringify(JSON.parse(slackManifest())))}`;
}

// ---- The form of a connection

export interface ChatConnectionForm {
  provider: ChatProvider;
  delivery: ChatConnection['delivery'];
  name: string;
  workspaceId: string;
  appId: string;
  botToken: string;
  appToken: string;
  clientSecret: string;
}

export function chatConnectionForm(provider: ChatProvider, connection?: ChatConnection): ChatConnectionForm {
  return {
    provider, delivery: connection?.delivery ?? (provider === 'Slack' ? 'Socket' : 'Https'), name: connection?.name ?? CHAT_PROVIDER_TEXT[provider],
    workspaceId: provider === 'Teams' ? connection?.workspaceId ?? '' : '', appId: provider === 'Teams' ? connection?.appId ?? '' : '', botToken: '', appToken: '', clientSecret: '',
  };
}

const GUID = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

/** What is wrong with a value that was typed, or null. An empty field is not yet wrong. */
export function chatFieldProblem(field: 'botToken' | 'appToken' | 'workspaceId' | 'appId' | 'clientSecret', value: string): string | null {
  const text = value.trim();
  if (!text) return null;
  if (field === 'appToken' && !text.startsWith('xapp-')) return text.startsWith('xoxb-') ? 'This is the bot token. The app-level token starts with xapp-.' : 'An app-level token starts with xapp-.';
  if (field === 'botToken' && !text.startsWith('xoxb-')) {
    if (text.startsWith('xapp-')) return 'This is the app-level token. The bot token starts with xoxb-.';
    return text.startsWith('xoxp-') ? 'This is a token of a person. The bot token starts with xoxb-.' : 'A bot token starts with xoxb-.';
  }
  if ((field === 'workspaceId' || field === 'appId') && !GUID.test(text)) return 'It looks like 00000000-0000-0000-0000-000000000000.';
  if (field === 'clientSecret' && GUID.test(text)) return 'This is the ID of the secret. Copy its Value, which Microsoft shows only once.';
  return null;
}

/** Whether the form can be sent. A stored connection keeps the credentials that are left empty. */
export function chatConnectionReady(form: ChatConnectionForm, stored = false): boolean {
  const fields = form.provider === 'Slack' ? ['botToken', 'appToken'] as const : ['workspaceId', 'appId', 'clientSecret'] as const;
  return !!form.name.trim() && fields.every((field) => !chatFieldProblem(field, form[field]) && (!!form[field].trim() || (stored && field !== 'workspaceId' && field !== 'appId')));
}

export function chatConnectionBody(form: ChatConnectionForm, stored = false): ChatConnectionRequest {
  const secret = (value: string) => value.trim() || undefined;
  return {
    name: form.name.trim(), ...(stored ? {} : { provider: form.provider }),
    ...(form.provider === 'Slack'
      ? { botToken: secret(form.botToken), appToken: secret(form.appToken) }
      : { delivery: form.delivery, workspaceId: form.workspaceId.trim(), appId: form.appId.trim(), clientSecret: secret(form.clientSecret) }),
  };
}

// ---- What state a connection is in, and what to do

export interface ChatStateBadge { text: string; tone: BadgeTone; icon: BadgeIcon; detail?: string }

/** Codes that end only when a person does something. Armada tries again by itself after any other. */
const TOKEN_CODES = ['invalid_auth', 'not_authed', 'token_revoked', 'token_expired', 'account_inactive', 'not_allowed_token_type', 'no_credentials', 'http_401'];
const APP_CODES = ['missing_scope', 'no_permission', 'link_disabled', 'access_denied', 'http_403', 'socket_mode_disabled', 'protocol_version'];
const OTHER_CODES = ['app_in_use', 'address_refused', 'unsupported'];

/** Whether a person has to act before the connection works again. */
export function chatNeedsPerson(connection: Pick<ChatConnection, 'state' | 'lastErrorCode'>): boolean {
  return connection.state === 'Failed' && !!connection.lastErrorCode && [...TOKEN_CODES, ...APP_CODES, ...OTHER_CODES].includes(connection.lastErrorCode);
}

/** Teams over https is connected as soon as Microsoft accepts the credentials; whether calls arrive shows only with the first. */
export function chatWaitsForFirstCall(connection: Pick<ChatConnection, 'state' | 'provider' | 'delivery' | 'lastEventUtc'>): boolean {
  return connection.state === 'Connected' && connection.provider === 'Teams' && connection.delivery === 'Https' && !connection.lastEventUtc;
}

export function chatStateBadge(connection: ChatConnection): ChatStateBadge {
  if (!connection.enabled || connection.state === 'Off') return { text: 'Off', tone: 'skipped', icon: 'stop', detail: 'Turned off. Nothing is read or posted.' };
  if (connection.state === 'Connecting') return { text: 'Connecting', tone: 'running', icon: 'spinner' };
  if (chatWaitsForFirstCall(connection)) return { text: 'Waiting for Microsoft', tone: 'pending', icon: 'clock', detail: 'Microsoft has not called yet. Check the messaging endpoint and the public address.' };
  if (connection.state === 'Connected') return { text: 'Connected', tone: 'success', icon: 'check' };
  return chatNeedsPerson(connection) ? { text: 'Needs you to act', tone: 'failed', icon: 'x' } : { text: 'Trying again', tone: 'warning', icon: 'clock', detail: 'Armada tries again by itself.' };
}

export type ChatRemedy = 'turn-on' | 'credentials' | 'app' | 'address' | 'https' | null;

/** The one action that leads out of the state of a connection. */
export function chatRemedy(connection: ChatConnection): ChatRemedy {
  if (!connection.enabled) return 'turn-on';
  const code = connection.state === 'Failed' ? connection.lastErrorCode : null;
  if (!code) return null;
  if (TOKEN_CODES.includes(code)) return 'credentials';
  if (code === 'address_refused') return 'address';
  if (connection.provider === 'Teams' && ['http_403', 'socket_mode_disabled', 'protocol_version'].includes(code)) return 'https';
  return APP_CODES.includes(code) ? 'app' : null;
}

/** The page where the app of a connection is changed. */
export function chatAppUrl(connection: Pick<ChatConnection, 'provider' | 'appId'>): string {
  if (connection.provider === 'Teams') return 'https://dev.teams.microsoft.com/apps';
  return connection.appId ? `https://api.slack.com/apps/${encodeURIComponent(connection.appId)}` : 'https://api.slack.com/apps';
}

// ---- Channels

/** The id of the channel in a link copied from Slack or Teams, or in the id itself; null when there is none. */
export function chatChannelId(provider: ChatProvider, text: string): string | null {
  const value = text.trim();
  if (provider === 'Slack') return (/^([CG][A-Z0-9]{5,})$/.exec(value) ?? /\/(?:archives|client\/[A-Z0-9]+)\/([CG][A-Z0-9]{5,})/.exec(value))?.[1] ?? null;
  let plain = value;
  try { plain = decodeURIComponent(value); } catch { /* Not a link; the text is read as it is. */ }
  return /19:[^/?#\s]+@thread\.\w+/.exec(plain)?.[0] ?? null;
}

/** What is wrong with a pasted channel, or null. */
export function chatChannelProblem(provider: ChatProvider, text: string): string | null {
  if (!text.trim() || chatChannelId(provider, text)) return null;
  if (provider === 'Slack') return /^#/.test(text.trim()) ? 'A name is not enough. In Slack, choose Copy link on the channel and paste it here.' : 'No channel found in this. In Slack, choose Copy link on the channel and paste it here.';
  return 'No channel found in this. In Teams, choose Get link to channel and paste it here.';
}

export const CHAT_KINDS: readonly ChatLinkKind[] = ['Office', 'TeamFeed', 'Lineage', 'NeedsYou'];

export const CHAT_KIND_TEXT: Record<ChatLinkKind, { name: string; detail: string }> = {
  Office: { name: 'Talk to an executive', detail: 'What people write is said to the executive, and the answer comes back to the thread.' },
  TeamFeed: { name: 'Follow a team', detail: 'What a manager and the team below do is posted there.' },
  Lineage: { name: 'Follow one piece of work', detail: 'What one request caused is posted there, until it is done.' },
  NeedsYou: { name: 'What needs you', detail: 'What waits for an answer is posted there.' },
};

/** Direct messages go to one person, so they can hold a conversation or what waits for that person. */
export function chatKinds(direct: boolean): readonly ChatLinkKind[] {
  return direct ? ['Office', 'NeedsYou'] : CHAT_KINDS;
}

export const CHAT_LISTEN_TEXT: Record<ChatListen, string> = { Mentions: 'Only messages that mention the app', Everything: 'Every message' };
export const CHAT_SHOW_TEXT: Record<ChatShow, string> = { Summaries: 'The first lines, with a link', Full: 'Whole texts' };

/** Where a link leads, as people name it. */
export function chatChannelName(link: Pick<ChatLink, 'channelId' | 'channelName'>, t: Translate): string {
  if (link.channelId === DIRECT_CHANNEL) return t('Direct messages');
  return link.channelName ? `#${link.channelName.replace(/^#/, '')}` : link.channelId;
}

/** What a linked channel is for, in a few words. `name` is the employee or the piece of work. */
export function chatPurposeText(kind: ChatLinkKind, name: string, t: Translate): string {
  if (kind === 'Office') return t('talk to {{name}}', { name });
  if (kind === 'TeamFeed') return t('follow the team of {{name}}', { name });
  return kind === 'Lineage' ? t('follow the work "{{name}}"', { name }) : t('what needs you');
}

/** The settings of a link, in one line. */
export function chatSettingsText(link: ChatLink, t: Translate): string {
  const parts = link.kind === 'Office' && link.channelId !== DIRECT_CHANNEL ? [t(CHAT_LISTEN_TEXT[link.listen])] : [];
  parts.push(t(CHAT_SHOW_TEXT[link.show]));
  if (link.posters === 'NamedPeople') parts.push(t('{people, plural, one {# person may write} other {# people may write}}', { people: link.userIds.length }));
  return parts.join(' · ');
}

// ---- The form of a link

export interface ChatLinkForm {
  connectionId: string;
  direct: boolean;
  channel: string;
  kind: ChatLinkKind;
  employeeId: string;
  lineageId: string;
  listen: ChatListen;
  show: ChatShow;
  posters: ChatPosters;
  userIds: string[];
  hasOutsidePeople: boolean;
}

/** What a page that adds a link knows already. */
export type ChatLinkStart = Partial<Pick<ChatLinkForm, 'connectionId' | 'kind' | 'employeeId' | 'lineageId' | 'direct'>>;

export function chatLinkForm(link?: ChatLink, start: ChatLinkStart = {}): ChatLinkForm {
  return {
    connectionId: link?.connectionId ?? start.connectionId ?? '', direct: link ? link.channelId === DIRECT_CHANNEL : start.direct ?? false, channel: '', kind: link?.kind ?? start.kind ?? 'Office',
    employeeId: link?.employeeId ?? start.employeeId ?? '', lineageId: link?.lineageId ?? start.lineageId ?? '', listen: link?.listen ?? 'Mentions', show: link?.show ?? 'Summaries',
    posters: link?.posters ?? 'LinkedPeople', userIds: link?.userIds ?? [], hasOutsidePeople: link?.hasOutsidePeople ?? false,
  };
}

/** What is still missing, or null when the form can be sent. */
export function chatLinkProblem(form: ChatLinkForm, provider: ChatProvider | undefined, stored = false): string | null {
  if (!stored) {
    if (!provider) return 'Choose a connection.';
    if (!form.direct && !form.channel.trim()) return 'Paste the link of a channel.';
    if (!form.direct && !chatChannelId(provider, form.channel)) return chatChannelProblem(provider, form.channel);
  }
  if (form.kind === 'Office' && !form.employeeId) return 'Choose an executive.';
  if (form.kind === 'TeamFeed' && !form.employeeId) return 'Choose a manager.';
  if (form.kind === 'Lineage' && !form.lineageId) return 'Choose a piece of work.';
  return form.posters === 'NamedPeople' && form.userIds.length === 0 ? 'Choose who may write.' : null;
}

export function chatLinkBody(form: ChatLinkForm, provider: ChatProvider | undefined, stored = false): ChatLinkRequest {
  return {
    ...(stored || !provider ? {} : { connectionId: form.connectionId, channelId: form.direct ? DIRECT_CHANNEL : chatChannelId(provider, form.channel) ?? '', kind: form.kind }),
    ...(form.kind === 'Office' || form.kind === 'TeamFeed' ? { employee: form.employeeId } : {}), ...(form.kind === 'Lineage' ? { lineageId: form.lineageId } : {}),
    listen: form.listen, show: form.show, posters: form.posters, ...(form.posters === 'NamedPeople' ? { userIds: form.userIds } : {}), hasOutsidePeople: form.hasOutsidePeople,
  };
}

// ---- Messages

export function chatPostBadge(post: Pick<ChatPost, 'state' | 'errorCode'>): ChatStateBadge {
  if (post.state === 'Sent') return { text: 'Posted', tone: 'success', icon: 'check' };
  if (post.state === 'Undelivered') return { text: 'Not delivered', tone: 'failed', icon: 'x' };
  if (post.errorCode === 'frozen') return { text: 'Held by a freeze', tone: 'warning', icon: 'lock' };
  return post.state === 'Sending' ? { text: 'Sending', tone: 'running', icon: 'spinner' } : { text: 'Waiting', tone: 'pending', icon: 'clock' };
}

/** Where a message of a conversation was written, when it was in a chat. */
export function chatSourceText(source: { provider: ChatProvider; channelName?: string | null }, t: Translate): string {
  const service = CHAT_PROVIDER_TEXT[source.provider] ?? source.provider;
  return source.channelName ? t('Written in {{service}}, {{channel}}', { service, channel: `#${source.channelName.replace(/^#/, '')}` }) : t('Written in {{service}}', { service });
}
