import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteChatConnection, enumerateChatLinks, enumerateChatPosts, getChatConnection, updateChatConnection } from 'armada-ai-client';
import type { ChatConnection } from 'armada-ai-client/types/models';
import ChatConnectForm from '../components/chat/ChatConnectForm';
import ChatLinksCard from '../components/chat/ChatLinksCard';
import ChatPeopleCard from '../components/chat/ChatPeopleCard';
import ChatPostsCard from '../components/chat/ChatPostsCard';
import ChatStep from '../components/chat/ChatStep';
import MyChatAccount from '../components/chat/MyChatAccount';
import TeamsAppSteps from '../components/chat/TeamsAppSteps';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import DialogShell from '../components/shared/DialogShell';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import WordBadge from '../components/shared/WordBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatAppUrl, chatRemedy, chatStateBadge, chatWaitsForFirstCall } from '../lib/chat';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import '../components/artifacts/Artifacts.css';

const SLOW_MS = 60_000;

/** One Slack workspace or Teams bot: whether it works and what to do, what is left to set up, its channels, people and messages. */
export default function ChatConnectionDetail() {
  const { t, formatDate, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const [connection, setConnection] = useState<ChatConnection | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [linked, setLinked] = useState<boolean | null>(null);
  const [channels, setChannels] = useState<{ linked: boolean; worked: boolean } | null>(null);
  const [changes, setChanges] = useState(0);
  const [slow, setSlow] = useState(false);
  const [editing, setEditing] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setConnection(await getChatConnection(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The connection could not be read.')));
    }
  }, [id, t]);
  const loadSteps = useCallback(() => {
    if (!admin) return;
    Promise.all([enumerateChatLinks({ maxResults: 1 }, { connectionId: id }), enumerateChatPosts({ maxResults: 100 }, { connectionId: id, state: 'Sent' })])
      .then(([links, posts]) => setChannels({ linked: links.objects.length > 0, worked: posts.objects.some((post) => !!post.linkId) })).catch(() => undefined);
  }, [admin, id]);
  useEffect(() => { setConnection(null); setChannels(null); setLinked(null); void load(); loadSteps(); }, [load, loadSteps]);
  useLiveRefresh(['chat.'], () => { void load(); loadSteps(); });

  const connecting = connection?.enabled === true && connection.state === 'Connecting';
  useEffect(() => {
    setSlow(false);
    if (!connecting) return undefined;
    const timer = setTimeout(() => setSlow(true), SLOW_MS);
    return () => clearTimeout(timer);
  }, [connecting]);

  const breadcrumb = [{ label: t('Chat'), to: CHAT_PATH }, { label: connection?.name ?? id }];
  if (!connection) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Chat connection')} />
        {problem === 'missing' ? <EmptyState title={t('Connection not found.')} actions={<Link className="btn btn-primary" to={CHAT_PATH}>{t('Open Chat')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  async function change(body: Parameters<typeof updateChatConnection>[1], done: string) {
    try {
      setConnection(await updateChatConnection(id, body));
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The connection could not be changed.')));
    }
  }

  async function remove() {
    setRemoving(false);
    try {
      await deleteChatConnection(id);
      pushToast('warning', t('{{name}} is removed.', { name: connection?.name ?? id }));
      navigate(CHAT_PATH);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The connection could not be removed.')));
    }
  }

  const { name } = connection;
  const service = CHAT_PROVIDER_TEXT[connection.provider];
  const remedy = admin ? chatRemedy(connection) : null;
  const turnOn = () => void change({ enabled: true }, t('{{name}} is on.', { name }));
  const teams = connection.provider === 'Teams';
  const works = connection.state === 'Connected';
  const steps = [works, linked === true, !!channels?.linked && channels.worked];
  const open = steps.indexOf(false);
  const stepState = (index: number) => (steps[index] ? 'done' : index === open ? 'open' : 'later');
  // Known only once the account and the channels were read; a connection that is off or broken is not "being set up".
  const setup = admin && connection.enabled && channels !== null && open >= 0 && connection.state !== 'Failed' && !(channels.worked && works);

  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={name} subtitle={connection.workspaceName ? `${service} · ${connection.workspaceName}` : service}
        actions={admin && (
          <>
            <button type="button" className="btn btn-sm" onClick={() => setEditing(true)}>{t('Edit')}</button>
            {connection.enabled && <button type="button" className="btn btn-sm" onClick={() => void change({ enabled: false }, t('{{name}} is off.', { name }))}>{t('Turn off')}</button>}
            <button type="button" className="btn btn-sm btn-danger" onClick={() => setRemoving(true)}>{t('Remove')}</button>
          </>
        )} />
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      <section className="card artifact-card" aria-labelledby="chat-state">
        <div className="authority-sections-head">
          <h3 id="chat-state">{t('State')}</h3>
          {remedy === 'turn-on' && <button type="button" className="btn btn-sm btn-primary" onClick={turnOn}>{t('Turn on')}</button>}
          {remedy === 'credentials' && <button type="button" className="btn btn-sm btn-primary" onClick={() => setEditing(true)}>{teams ? t('Replace the client secret') : t('Replace the tokens')}</button>}
          {remedy === 'app' && <a className="btn btn-sm btn-primary" href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the app in {{service}}', { service })}</a>}
          {remedy === 'address' && <Link className="btn btn-sm btn-primary" to="/server?tab=a2a">{t('Open the allowed addresses')}</Link>}
          {remedy === 'https' && (
            <div className="chat-buttons">
              <a className="btn btn-sm" href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the Teams Developer Portal')}</a>
              {connection.delivery === 'Socket' && <button type="button" className="btn btn-sm btn-primary" onClick={() => void change({ delivery: 'Https' }, t('{{name}} uses https now.', { name }))}>{t('Use https')}</button>}
            </div>
          )}
        </div>
        <div role="status">
          <p><WordBadge badge={chatStateBadge(connection)} />{works && connection.connectedUtc && !chatWaitsForFirstCall(connection) && <span className="text-dim" title={formatDateTime(connection.connectedUtc)}> {formatRelativeTime(connection.connectedUtc)}</span>}</p>
          {!connection.enabled && <p>{t('Turned off. Nothing is read or posted.')}</p>}
          {connection.enabled && connection.state === 'Failed' && <p>{t(connection.lastError ?? '')}</p>}
          {connecting && slow && <p>{t('This takes longer than usual. Armada keeps trying.')}</p>}
          {!setup && chatWaitsForFirstCall(connection) && <p>{t('Microsoft has not called yet. Check the messaging endpoint and the public address.')}</p>}
        </div>
        {works && <p className="text-dim">{connection.lastEventUtc ? t('Last message read {{when}}', { when: formatRelativeTime(connection.lastEventUtc) }) : t('No message read yet')}</p>}
        {connection.secretExpiresUtc && <p className="text-dim">{t('The client secret ends on {{date}}.', { date: formatDate(connection.secretExpiresUtc) })}</p>}
        {admin && connection.missingPermissions.length > 0 && (
          <>
            <p>{t('The app was not allowed everything. What does not work without it:')} <a href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the app in {{service}}', { service })}</a></p>
            <ul>{connection.missingPermissions.map((row) => <li key={row.permission}><code>{row.permission}</code>: {t(row.effect)}</li>)}</ul>
          </>
        )}
      </section>
      {setup && (
        <section className="card artifact-card" aria-labelledby="chat-setup">
          <h3 id="chat-setup">{t('Finish setting up')}</h3>
          <ol className="chat-steps">
            <ChatStep title={t('Connect')} state={stepState(0)} note={connection.workspaceName ? t('Connected to {{name}}', { name: connection.workspaceName }) : null}><p className="text-dim">{t('Armada is connecting. This page changes by itself.')}</p></ChatStep>
            {/* Armada keeps nothing of a message that no channel link asks for, so the code is the first one it can hear from Teams. */}
            <ChatStep title={teams ? t('Set up the bot and link your own account') : t('Link your own chat account')} state={stepState(1)}>{teams && <TeamsAppSteps connection={connection} />}<MyChatAccount connection={connection} onLinked={setLinked} /></ChatStep>
            <ChatStep title={t('Link a channel and send a test')} state={stepState(2)}>
              <p>{channels?.linked ? t('Under Channels below, choose Test. The setup is done when the test arrives.') : t('Invite the app to a channel, then choose Link a channel below. You can also link the direct messages to the app.')}</p>
            </ChatStep>
          </ol>
        </section>
      )}
      <ChatLinksCard connection={connection} onChanged={() => { loadSteps(); setChanges((count) => count + 1); }} />
      <ChatPeopleCard connection={connection} withMine={!setup} onLinked={setLinked} />
      {admin && <ChatPostsCard connectionId={connection.id} changes={changes} />}
      {editing && (
        <DialogShell open title={t('Edit {{name}}', { name })} onClose={() => setEditing(false)} subtitle={t('Armada connects again when you save.')}>
          <ChatConnectForm provider={connection.provider} connection={connection} onCancel={() => setEditing(false)} onSaved={(saved) => { setEditing(false); setConnection(saved); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />
        </DialogShell>
      )}
      <ConfirmDialog open={removing} title={t('Remove {{name}}?', { name })} message={t('Armada stops reading and posting there, and forgets its tokens, its channels and the linked accounts. Conversations stay.')} confirmLabel={t('Remove')} danger onConfirm={() => void remove()} onCancel={() => setRemoving(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
