import type { CHAT_ANSWER_KINDS, ChatConnection, ChatConnectionRequest, ChatLink, ChatLinkKind, ChatLinkRequest, ChatListen, ChatPost, ChatPosters, ChatProvider, ChatShow } from 'armada-ai-client/types/models';
import type { BadgeIcon, BadgeTone } from './badgeTypes';
import type { Translate } from './deploymentApprovalLabel';
import { dateField, endOfDay } from './secrets';

// Slack and Microsoft Teams: the words for a connection and a linked channel, what is wrong and what to do, and the forms.
// Shared by the clients. Pure; every string is an English catalog key.

export const CHAT_PATH = '/server?tab=integrations&part=chat';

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
  /** Teams: the day the secret runs out, as a date field has it. */
  secretExpires: string;
}

export function chatConnectionForm(provider: ChatProvider, connection?: ChatConnection): ChatConnectionForm {
  return {
    provider, delivery: connection?.delivery ?? (provider === 'Slack' ? 'Socket' : 'Https'), name: connection?.name ?? CHAT_PROVIDER_TEXT[provider],
    workspaceId: provider === 'Teams' ? connection?.workspaceId ?? '' : '', appId: provider === 'Teams' ? connection?.appId ?? '' : '', botToken: '', appToken: '', clientSecret: '', secretExpires: dateField(connection?.secretExpiresUtc),
  };
}

/** The name of a new connection: the service, with a number when there is one already. */
export function chatFreeName(provider: ChatProvider, taken: readonly string[]): string {
  const name = CHAT_PROVIDER_TEXT[provider];
  const used = new Set(taken.map((other) => other.toLowerCase()));
  for (let number = 1; ; number++) {
    const free = number === 1 ? name : `${name} ${number}`;
    if (!used.has(free.toLowerCase())) return free;
  }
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
      : { delivery: form.delivery, workspaceId: form.workspaceId.trim(), appId: form.appId.trim(), clientSecret: secret(form.clientSecret), secretExpiresUtc: form.secretExpires ? endOfDay(form.secretExpires) : undefined }),
  };
}

// ---- What state a connection is in, and what to do

export interface ChatStateBadge { text: string; tone: BadgeTone; icon: BadgeIcon; detail?: string }

/** Codes that end only when a person does something. Armada tries again by itself after any other. */
const TOKEN_CODES = ['invalid_auth', 'not_authed', 'token_revoked', 'token_expired', 'account_inactive', 'not_allowed_token_type', 'no_credentials', 'http_400', 'http_401', 'invalid_client', 'unauthorized_client', 'invalid_request', 'invalid_tenant'];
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

/** Opens the direct messages with the app; null when the service has no link for it. */
export function chatDirectUrl(connection: Pick<ChatConnection, 'provider' | 'appId' | 'workspaceId'>): string | null {
  if (connection.provider !== 'Slack' || !connection.appId) return null;
  return `https://slack.com/app_redirect?app=${encodeURIComponent(connection.appId)}${connection.workspaceId ? `&team=${encodeURIComponent(connection.workspaceId)}` : ''}`;
}

/** The page where the app of a connection is changed. */
export function chatAppUrl(connection: Pick<ChatConnection, 'provider' | 'appId'>): string {
  if (connection.provider === 'Teams') return 'https://dev.teams.microsoft.com/apps';
  return connection.appId ? `https://api.slack.com/apps/${encodeURIComponent(connection.appId)}` : 'https://api.slack.com/apps';
}

// ---- Channels

/** The id of the channel in a link copied from Slack or Teams, or in the id itself, or the #name of a Slack channel, which the server looks up; null when there is none. */
export function chatChannelId(provider: ChatProvider, text: string): string | null {
  const value = text.trim();
  if (provider === 'Slack' && /^#[^\s#]+$/.test(value)) return value.toLowerCase();
  if (provider === 'Slack') return (/^([CG][A-Z0-9]{5,})$/.exec(value) ?? /\/(?:archives|client\/[A-Z0-9]+)\/([CG][A-Z0-9]{5,})/.exec(value))?.[1] ?? null;
  let plain = value;
  try { plain = decodeURIComponent(value); } catch { /* Not a link; the text is read as it is. */ }
  return /19:[^/?#\s]+@thread\.\w+/.exec(plain)?.[0] ?? null;
}

/** What is wrong with a pasted channel, or null. */
export function chatChannelProblem(provider: ChatProvider, text: string): string | null {
  if (!text.trim() || chatChannelId(provider, text)) return null;
  if (provider === 'Slack') return 'No channel found in this. Write its name with #, such as #builds, or choose Copy link on the channel in Slack and paste it here.';
  return 'No channel found in this. In Teams, choose Get link to channel and paste it here.';
}

export const CHAT_KINDS: readonly ChatLinkKind[] = ['Office', 'TeamFeed', 'Lineage', 'NeedsYou'];

export const CHAT_KIND_TEXT: Record<ChatLinkKind, { name: string; detail: string }> = {
  Office: { name: 'Talk to an executive', detail: 'What people write is said to the executive, and the answer comes back to the thread.' },
  TeamFeed: { name: 'Follow a team', detail: 'What its employees say to each other is posted there.' },
  Lineage: { name: 'Follow one piece of work', detail: 'What employees say about it is posted there.' },
  NeedsYou: { name: 'What needs you', detail: 'What waits for an answer is posted there.' },
};

/** The kinds that show what employees say to each other. Only the organization's own people may read such a channel. */
export function chatIsFeed(kind: ChatLinkKind): boolean {
  return kind === 'TeamFeed' || kind === 'Lineage';
}

/** Direct messages go to one person, so they can hold a conversation or what waits for that person. */
export function chatKinds(direct: boolean): readonly ChatLinkKind[] {
  return direct ? ['Office', 'NeedsYou'] : CHAT_KINDS;
}

export const CHAT_LISTEN_TEXT: Record<ChatListen, string> = { Mentions: 'Only messages that mention the app', Everything: 'Every message' };
export const CHAT_SHOW_TEXT: Record<ChatShow, string> = { Summaries: 'The first lines, with a link', Full: 'Whole texts' };

/** What can be answered on a card in chat, kind by kind, with the buttons its cards get there. Chat can turn things down or try again; every approval stays in Armada. */
export type ChatAnswerKind = (typeof CHAT_ANSWER_KINDS)[number];

export const CHAT_ANSWER_TEXT: Record<ChatAnswerKind, { name: string; answers: string }> = {
  review: { name: 'Reviews of finished work', answers: 'Deny' },
  deployment_approval: { name: 'Deployments to approve', answers: 'Deny' },
  proposal: { name: 'Requests from employees', answers: 'Deny' },
  cli_permission: { name: 'Commands a captain asks about', answers: 'Deny' },
  landing_failed: { name: 'Work that could not land', answers: 'Retry landing, Cancel the work' },
  failed: { name: 'Missions that failed', answers: 'Restart' },
  wake_attention: { name: 'What a standing order found', answers: 'Resume, Pause' },
};

/** What a NeedsYou link lets people answer in chat, in a few words. */
export function chatAnswersText(answerKinds: readonly string[] | undefined, t: Translate): string {
  const count = answerKinds?.length ?? 0;
  return count === 0 ? t('Answered only in Armada') : t('{kinds, plural, one {# kind can be answered in chat} other {# kinds can be answered in chat}}', { kinds: count });
}

/** The kinds of Needs You a link can let people answer in chat, in the order of the form. */
export const CHAT_ANSWER_CHOICES = Object.keys(CHAT_ANSWER_TEXT) as readonly ChatAnswerKind[];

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
  if (chatIsFeed(link.kind)) parts.push(t('One thread for each piece of work'));
  parts.push(t(CHAT_SHOW_TEXT[link.show]));
  if (link.posters === 'NamedPeople') parts.push(t('{people, plural, one {# person may write} other {# people may write}}', { people: link.userIds.length }));
  if (link.outsidersMayWake) parts.push(t('People who have not linked an account may wake it'));
  if (link.kind === 'NeedsYou') parts.push(chatAnswersText(link.answerKinds, t));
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
  outsidersMayWake: boolean;
  /** NeedsYou: the kinds that can be answered in chat. */
  answerKinds: string[];
}

/** What a page that adds a link knows already. */
export type ChatLinkStart = Partial<Pick<ChatLinkForm, 'connectionId' | 'kind' | 'employeeId' | 'lineageId' | 'direct'>>;

export function chatLinkForm(link?: ChatLink, start: ChatLinkStart = {}): ChatLinkForm {
  return {
    connectionId: link?.connectionId ?? start.connectionId ?? '', direct: link ? link.channelId === DIRECT_CHANNEL : start.direct ?? false, channel: '', kind: link?.kind ?? start.kind ?? 'Office',
    employeeId: link?.employeeId ?? start.employeeId ?? '', lineageId: link?.lineageId ?? start.lineageId ?? '', listen: link?.listen ?? 'Mentions', show: link?.show ?? 'Summaries',
    posters: link?.posters ?? 'LinkedPeople', userIds: link?.userIds ?? [], hasOutsidePeople: link?.hasOutsidePeople ?? false, outsidersMayWake: link?.outsidersMayWake ?? false,
    answerKinds: link?.answerKinds ?? [],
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
    listen: form.listen, show: form.show, posters: form.posters, ...(form.posters === 'NamedPeople' ? { userIds: form.userIds } : {}), hasOutsidePeople: !chatIsFeed(form.kind) && form.hasOutsidePeople, ...(form.kind === 'Office' && !form.direct ? { outsidersMayWake: form.outsidersMayWake } : {}),
    ...(form.kind === 'NeedsYou' ? { answerKinds: form.answerKinds } : {}),
  };
}

// ---- Messages

/** One thread of a feed: the post that opens it, and what was said below it, oldest first. */
export interface ChatFeedThread { opening: ChatPost; replies: ChatPost[] }

/** The threads of a feed, the one that was written in last first. `posts` holds the newest posts of its connection. */
export function chatFeedThreads(posts: readonly ChatPost[], linkId: string): ChatFeedThread[] {
  const own = posts.filter((post) => post.linkId === linkId && post.sourceKey).sort((a, b) => a.createdUtc.localeCompare(b.createdUtc));
  const threads = own.filter((post) => !post.threadPostId && !post.threadId).map((opening) => ({ opening, replies: [] as ChatPost[] }));
  for (const post of own) threads.find(({ opening }) => opening.id === post.threadPostId || (!!post.threadId && opening.providerMessageId === post.threadId))?.replies.push(post);
  const last = (thread: ChatFeedThread) => (thread.replies[thread.replies.length - 1] ?? thread.opening).createdUtc;
  return threads.sort((a, b) => last(b).localeCompare(last(a)));
}

/** The plain first words of a post: its marks are for the chat service. */
export function chatPlainText(text: string, length = 240): string {
  const plain = text.replace(/\*\*/g, '');
  return plain.length > length ? `${plain.slice(0, length)}...` : plain;
}

/** Whether an answer came back, or a test or a feed reached a channel. A reply to a code does not count. */
export function chatHasWorked(posts: readonly ChatPost[], links: readonly ChatLink[]): boolean {
  return posts.some((post) => post.state === 'Sent' && (!!post.conversationId || links.some((link) => link.id === post.linkId && link.channelId === post.channelId)));
}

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
