import * as vscode from 'vscode';
import { createChatLinkCode, enumerateChatConnections, enumerateChatPeople, unlinkChatPerson, whoami } from 'armada-ai-client';
import type { ChatConnection, ChatPerson } from 'armada-ai-client/types/models';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatConnectionHref, chatStateBadge } from '@dashboard/lib/chat';
import { chatLinkCommand, chatStateDetail, chatWarnings, ownChatAccounts } from '@dashboard/lib/chatAccount';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';

/** The words of these dialogs as the caller gives them: a name in braces is filled in. */
const translate = (text: string, params?: Record<string, string | number | null | undefined>): string => tf(text, params ?? {});

export interface ChatPick { label: string; description: string; detail?: string; connection?: ChatConnection; person?: ChatPerson; act: 'connection' | 'setup' | 'code' | 'unlink' | 'dashboard' }

/** The first list: every connection with its state, and the way to set one up. */
export function connectionPicks(connections: ChatConnection[], admin: boolean): ChatPick[] {
  const picks: ChatPick[] = connections.map((connection) => ({ label: connection.name, description: `${CHAT_PROVIDER_TEXT[connection.provider]} · ${t(chatStateBadge(connection).text)}`, detail: [chatStateDetail(connection, translate), ...(admin ? chatWarnings(connection, translate, (utc) => new Date(utc).toLocaleDateString()) : [])].filter(Boolean).join(' ') || undefined, connection, act: 'connection' }));
  if (admin) picks.push({ label: `$(gear) ${t('Set up on the dashboard')}`, description: connections.length ? '' : t('No chat service is connected yet.'), act: 'setup' });
  return picks;
}

/** What a person can do with one connection: their own account first. */
export function accountPicks(connection: ChatConnection, own: ChatPerson[], admin: boolean): ChatPick[] {
  const picks: ChatPick[] = own.map((person) => ({ label: t('Unlink'), description: tf('Linked as {{name}}', { name: person.accountName || person.accountId }), detail: t('What this account writes counts as text from a stranger at once.'), connection, person, act: 'unlink' }));
  if (!own.length) picks.push({ label: t('Get a code'), description: connection.state === 'Connected' ? '' : t('This works once the connection does.'), detail: t('Link your chat account. Until then, Armada treats what you write there as text from a stranger.'), connection, act: 'code' });
  if (admin) picks.push({ label: t('Open on the dashboard'), description: '', connection, act: 'dashboard' });
  return picks;
}

async function linkAccount(connection: ChatConnection): Promise<void> {
  const code = await createChatLinkCode(connection.id);
  const command = chatLinkCommand(code.code);
  const message = `${tf('Send this to the app in {{service}}, as a direct message:', { service: CHAT_PROVIDER_TEXT[connection.provider] })} ${command}`;
  const until = new Date(code.expiresUtc).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
  const picked = await vscode.window.showInformationMessage(message, { modal: true, detail: tf('It works once, until {{time}}.', { time: until }) }, t('Copy'));
  if (picked) await vscode.env.clipboard.writeText(command);
}

async function unlink(person: ChatPerson): Promise<void> {
  const name = person.accountName || person.accountId;
  const picked = await vscode.window.showWarningMessage(tf('Unlink {{name}}?', { name }), { modal: true, detail: t('What this account writes counts as text from a stranger at once.') }, t('Unlink'));
  if (!picked) return;
  await unlinkChatPerson(person.id);
  void vscode.window.showInformationMessage(`Armada: ${tf('{{name}} is not linked any more.', { name })}`);
}

/** Slack and Teams: how they stand, and the person's own account there. Setting them up is for the dashboard. */
export function registerChatAccounts(openDashboard: (route: string) => Promise<boolean>): vscode.Disposable {
  return vscode.commands.registerCommand('armada.chat.accounts', async () => {
    const title = `Armada: ${t('Slack and Microsoft Teams...').replace('...', '')}`;
    try {
      const me = await whoami();
      const admin = Boolean(me.user?.isAdmin || me.user?.isTenantAdmin);
      const connections = (await enumerateChatConnections({ maxResults: 100 })).objects;
      if (!connections.length && !admin) {
        void vscode.window.showInformationMessage(`Armada: ${t('No chat service is connected yet.')} ${t('Ask an admin of your organization to do it.')}`);
        return;
      }
      const first = await vscode.window.showQuickPick(connectionPicks(connections, admin), { title, matchOnDescription: true });
      if (first?.act === 'setup') await openDashboard(CHAT_PATH);
      if (!first?.connection) return;
      const people = (await enumerateChatPeople({ maxResults: 100 }, { connectionId: first.connection.id, userId: me.user?.id })).objects;
      const second = await vscode.window.showQuickPick(accountPicks(first.connection, ownChatAccounts(people, first.connection.id, me.user?.id), admin), { title: `${title} (${first.connection.name})` });
      if (second?.act === 'code') await linkAccount(first.connection);
      else if (second?.act === 'unlink' && second.person) await unlink(second.person);
      else if (second?.act === 'dashboard') await openDashboard(chatConnectionHref(first.connection.id));
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
}
