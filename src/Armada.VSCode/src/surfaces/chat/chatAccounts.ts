import * as vscode from 'vscode';
import { createChatLinkCode, enumerateChatConnections, enumerateChatLinks, enumerateChatPeople, enumerateEmployees, unlinkChatPerson, whoami } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ChatConnection, ChatPerson } from 'armada-ai-client/types/models';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatConnectionHref, chatStateBadge } from '@dashboard/lib/chat';
import { chatChannelLines, chatLinkCommand, chatStateDetail, chatWarnings, ownChatAccounts, type ChatChannelLine } from '@dashboard/lib/chatAccount';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';

/** The words of these dialogs as the caller gives them: a name in braces is filled in. */
const translate = (text: string, params?: Record<string, string | number | null | undefined>): string => tf(text, params ?? {});

export interface ChatPick { label: string; description: string; detail?: string; kind?: vscode.QuickPickItemKind; connection?: ChatConnection; person?: ChatPerson; act: 'connection' | 'setup' | 'code' | 'unlink' | 'dashboard' | 'heading' }

/** The first list: every connection with its state, and the way to set one up. A row shows one line, so it says only that a permission is missing. */
export function connectionPicks(connections: ChatConnection[], admin: boolean): ChatPick[] {
  const picks: ChatPick[] = connections.map((connection) => {
    const warnings = admin ? chatWarnings({ ...connection, missingPermissions: [] }, translate, (utc) => new Date(utc).toLocaleDateString()) : [];
    if (admin && connection.missingPermissions?.length) warnings.push(t('The app was not allowed everything.'));
    return { label: connection.name, description: `${CHAT_PROVIDER_TEXT[connection.provider]} · ${t(chatStateBadge(connection).text)}`, detail: [chatStateDetail(connection, translate), ...warnings].filter(Boolean).join(' ') || undefined, connection, act: 'connection' };
  });
  if (admin) picks.push({ label: `$(gear) ${t('Set up on the dashboard')}`, description: connections.length ? '' : t('No chat service is connected yet.'), act: 'setup' });
  return picks;
}

/** What a person can do with one connection: link their account, then where to talk to whom, what the app lacks, and last what ends something. */
export function accountPicks(connection: ChatConnection, own: ChatPerson[], admin: boolean, channels: ChatChannelLine[] = []): ChatPick[] {
  const picks: ChatPick[] = [];
  if (!own.length && connection.state === 'Connected') picks.push({ label: t('Get a code'), description: '', detail: t('Link your chat account. Until then, Armada treats what you write there as text from a stranger.'), connection, act: 'code' });
  if (channels.length) picks.push({ label: t('Channels'), description: '', kind: vscode.QuickPickItemKind.Separator, act: 'heading' });
  for (const line of channels) picks.push({ label: line.channel, description: line.purpose, connection, act: 'dashboard' });
  if (admin) {
    if (channels.length && connection.missingPermissions?.length) picks.push({ label: '', description: '', kind: vscode.QuickPickItemKind.Separator, act: 'heading' });
    for (const row of connection.missingPermissions ?? []) picks.push({ label: `$(warning) ${row.permission}`, description: t('Missing permission'), detail: t(row.effect), connection, act: 'dashboard' });
    picks.push({ label: t('Open on the dashboard'), description: '', connection, act: 'dashboard' });
  }
  for (const person of own) picks.push({ label: t('Unlink'), description: tf('Linked as {{name}}', { name: person.accountName || person.accountId }), connection, person, act: 'unlink' });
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
      const connectionId = first.connection.id;
      const [own, links] = await Promise.all([enumerateChatPeople({ maxResults: 100 }, { connectionId, userId: me.user?.id }), listAll((page) => enumerateChatLinks(page, { connectionId }))]);
      const names = new Map((links.objects.some((link) => link.employeeId) ? await listAll(enumerateEmployees).then((page) => page.objects).catch(() => []) : []).map((employee) => [employee.id, employee.name]));
      const picks = accountPicks(first.connection, ownChatAccounts(own.objects, connectionId, me.user?.id), admin, chatChannelLines(links.objects, connectionId, (id) => names.get(id) ?? id, translate));
      if (!picks.length) {
        void vscode.window.showInformationMessage(`Armada: ${t('You can link your chat account here once the connection works.')}`);
        return;
      }
      const second = await vscode.window.showQuickPick(picks, { title: `${title} (${first.connection.name})` });
      if (second?.act === 'code') await linkAccount(first.connection);
      else if (second?.act === 'unlink' && second.person) await unlink(second.person);
      else if (second?.act === 'dashboard') await openDashboard(chatConnectionHref(first.connection.id));
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
}
