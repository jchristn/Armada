import { useState } from 'react';
import { Linking, StyleSheet, View } from 'react-native';
import { createChatLinkCode, enumerateChatConnections, enumerateChatLinks, enumerateChatPeople, enumerateEmployees, unlinkChatPerson } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ChatConnection, ChatLinkCodeResult, ChatPerson } from 'armada-ai-client/types/models';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatConnectionHref, chatStateBadge } from '@dashboard/lib/chat';
import { chatChannelLines, chatLinkCommand, chatStateDetail, chatWarnings, ownChatAccounts, type ChatChannelLine } from '@dashboard/lib/chatAccount';
import { useAuth } from '../../auth/AuthContext';
import { ActionBar, DetailBody, DetailPending, Field, FieldCard } from '../../components/resource/DetailParts';
import { useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { dashboardUrlFor } from '../../navigation/dashboardUrl';
import { useNotifications } from '../../notifications/NotificationContext';
import { copyText } from '../../platform/shareText';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

interface ConnectionCardProps {
  connection: ChatConnection;
  accounts: ChatPerson[];
  channels: ChatChannelLine[];
  onChanged: () => void;
  /** Opens a page of the dashboard, or null without a server address. */
  onDashboard: ((path: string) => void) | null;
}

function ConnectionCard({ connection, accounts, channels, onChanged, onDashboard }: ConnectionCardProps) {
  const { t, formatDate, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const { confirm, dialog } = useConfirm('chat-unlink');
  const [code, setCode] = useState<ChatLinkCodeResult | null>(null);
  const [busy, setBusy] = useState(false);
  const state = chatStateBadge(connection);
  const detail = chatStateDetail(connection, t);
  const notes = [...(detail ? [detail] : []), ...(isAdmin || isTenantAdmin ? chatWarnings(connection, t, formatDate) : [])];
  const connected = connection.state === 'Connected';
  const command = code && accounts.length === 0 ? chatLinkCommand(code.code) : null;

  async function act(work: () => Promise<void>) {
    setBusy(true);
    try { await work(); } catch (err: unknown) { pushToast('error', errorText(err, t('That did not work.'))); } finally { setBusy(false); }
  }

  return (
    <FieldCard title={connection.name} testID={`chat-${connection.id}`}>
      <Field label={CHAT_PROVIDER_TEXT[connection.provider]} value={<StatusBadge label={t(state.text)} tone={state.tone} />} />
      {notes.length ? <View style={styles.part}>{notes.map((line) => <AppText key={line} muted style={resourceStyles.pad}>{line}</AppText>)}</View> : null}
      {channels.map((line) => <Field key={line.id} label={line.channel} value={line.purpose} />)}
      {accounts.map((person) => {
        const name = person.accountName || person.accountId;
        return <Field key={person.id} label={t('Your chat account')} value={t('Linked as {{name}}', { name })} />;
      })}
      <View style={styles.part}>
        {accounts.length === 0 && !command ? <AppText muted={!connected} style={resourceStyles.pad}>{connected ? t('Link your chat account. Until then, Armada treats what you write there as text from a stranger.') : t('You can link your chat account here once the connection works.')}</AppText> : null}
        {command && code ? (
          <>
            <AppText style={resourceStyles.pad}>{t('Send this to the app in {{service}}, as a direct message:', { service: CHAT_PROVIDER_TEXT[connection.provider] })}</AppText>
            <AppText variant="mono" selectable style={resourceStyles.pad} testID="chat-code">{command}</AppText>
            <AppText muted style={resourceStyles.pad}>{t('It works once, until {{time}}. This page changes by itself when the account is linked.', { time: formatDateTime(code.expiresUtc) })}</AppText>
          </>
        ) : null}
        <ActionBar>
          {command ? <Button label={t('Copy')} icon="copy-outline" onPress={() => void copyText(command).then(() => pushToast('success', t('Copied')))} testID="chat-copy" /> : null}
          {accounts.length === 0 && !command && connected ? <Button label={t('Get a code')} busy={busy} disabled={busy} onPress={() => void act(async () => setCode(await createChatLinkCode(connection.id)))} testID={`chat-code-${connection.id}`} /> : null}
          {accounts.map((person) => (
            <Button
              key={person.id}
              label={accounts.length > 1 ? t('Unlink {{name}}', { name: person.accountName || person.accountId }) : t('Unlink')}
              variant="secondary"
              disabled={busy}
              onPress={() => confirm({
                title: t('Unlink {{name}}?', { name: person.accountName || person.accountId }),
                message: t('What this account writes counts as text from a stranger at once.'),
                confirmLabel: t('Unlink'),
                danger: true,
                onConfirm: () => act(async () => { await unlinkChatPerson(person.id); setCode(null); onChanged(); }),
              })}
              testID={`chat-unlink-${person.id}`}
            />
          ))}
          {(isAdmin || isTenantAdmin) && onDashboard ? <Button label={t('Open on the dashboard')} variant="ghost" icon="desktop-outline" onPress={() => onDashboard(chatConnectionHref(connection.id))} testID={`chat-dashboard-${connection.id}`} /> : null}
        </ActionBar>
      </View>
      {dialog}
    </FieldCard>
  );
}

/** Settings > Chat: how Slack and Teams stand, and the person's own account there. They are set up on the dashboard. */
export function ChatTab() {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin, user, activeProfile } = useAuth();
  const userId = user?.user?.id;
  const chat = useLoad(async () => {
    const [connections, people, links] = await Promise.all([enumerateChatConnections({ maxResults: 100 }), enumerateChatPeople({ maxResults: 100 }, { userId }), listAll(enumerateChatLinks)]);
    const employees = links.objects.some((link) => link.employeeId) ? await listAll(enumerateEmployees).then((page) => page.objects).catch(() => []) : [];
    return { connections: connections.objects, people: people.objects, links: links.objects, names: new Map(employees.map((employee) => [employee.id, employee.name])) };
  }, [userId], { live: ['chat.'], fallbackError: t('The chat connections could not be read.') });
  const admin = isAdmin || isTenantAdmin;
  const url = activeProfile?.url;
  const onDashboard = url ? (path: string) => void Linking.openURL(dashboardUrlFor(url, path)) : null;
  if (!chat.data) return <DetailPending loading={chat.loading} error={chat.error} onRetry={() => void chat.reload()} />;
  return (
    <DetailBody refreshing={chat.refreshing} onRefresh={() => void chat.refresh()} testID="chat">
      <AppText muted style={resourceStyles.pad}>{t('Talk to your executives in Slack or Microsoft Teams, and follow what your employees do.')}</AppText>
      {chat.data.connections.length === 0 ? (
        <AppText style={resourceStyles.pad}>{`${t('No chat service is connected yet.')}${admin ? '' : ` ${t('Ask an admin of your organization to do it.')}`}`}</AppText>
      ) : null}
      {chat.data.connections.map((connection) => (
        <ConnectionCard key={connection.id} connection={connection} accounts={ownChatAccounts(chat.data?.people ?? [], connection.id, userId)}
          channels={chatChannelLines(chat.data?.links ?? [], connection.id, (id) => chat.data?.names.get(id) ?? id, t)} onChanged={() => void chat.reload()} onDashboard={onDashboard} />
      ))}
      {admin && onDashboard ? <Button label={t('Set up on the dashboard')} variant="secondary" icon="desktop-outline" onPress={() => onDashboard(CHAT_PATH)} style={resourceStyles.create} testID="chat-setup" /> : null}
    </DetailBody>
  );
}

const styles = StyleSheet.create({ part: { paddingTop: spacing.md } });
