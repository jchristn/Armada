import type { ChatConnection, ChatLink, ChatMessageSource, ChatPerson } from 'armada-ai-client/types/models';
import { chatChannelName, chatNeedsPerson, chatPurposeText, chatSourceText, chatStateBadge } from './chat';
import type { Translate } from './deploymentApprovalLabel';

// What the phone and VS Code say of chat: how a connection stands, the person's own account, and where a message came from.
// Pure; every string is an English catalog key.

/** What a person writes to the app to link their account. */
export function chatLinkCommand(code: string): string {
  return `link ${code}`;
}

/** The accounts of one person in one connection. A server sends an admin everybody's. */
export function ownChatAccounts(people: readonly ChatPerson[], connectionId: string, userId: string | null | undefined): ChatPerson[] {
  return people.filter((person) => person.connectionId === connectionId && person.userId === userId);
}

/** How a connection stands and what helps, or null when it works. */
export function chatStateDetail(connection: ChatConnection, t: Translate): string | null {
  const detail = chatStateBadge(connection).detail;
  const failed = connection.state === 'Failed' && connection.enabled;
  return [failed && connection.lastError ? t(connection.lastError) : '', detail && !(failed && chatNeedsPerson(connection)) ? t(detail) : ''].filter(Boolean).join(' ') || null;
}

/** What a connection still lacks: permissions the app was not given, and the day a Teams client secret ends. */
export function chatWarnings(connection: ChatConnection, t: Translate, formatDate: (utc: string) => string): string[] {
  const missing = connection.missingPermissions ?? [];
  return [
    ...(connection.secretExpiresUtc ? [t('The client secret ends on {{date}}.', { date: formatDate(connection.secretExpiresUtc) })] : []),
    ...(missing.length ? [t('The app was not allowed everything. What does not work without it:'), ...missing.map((row) => `${row.permission}: ${t(row.effect)}`)] : []),
  ];
}

/** Where a message was written and what became of it there, in one line. */
export function chatSourceLine(source: ChatMessageSource, t: Translate): string {
  const after = source.deletedUtc ? t('deleted there since') : source.editedUtc ? t('changed there since') : '';
  return [chatSourceText(source, t), after].filter(Boolean).join(' · ');
}

export interface ChatChannelLine { id: string; channel: string; purpose: string }

/** The linked channels of a connection and what each is for: where to talk to whom, and where to follow what. */
export function chatChannelLines(links: readonly ChatLink[], connectionId: string, employeeName: (id: string) => string, t: Translate): ChatChannelLine[] {
  return links.filter((link) => link.connectionId === connectionId && link.enabled).map((link) => {
    const purpose = chatPurposeText(link.kind, link.employeeId ? employeeName(link.employeeId) : link.lineageId ?? '-', t);
    // The dashboard has these words inside a sentence; here they start one.
    return { id: link.id, channel: chatChannelName(link, t), purpose: purpose.charAt(0).toLocaleUpperCase() + purpose.slice(1) };
  });
}
