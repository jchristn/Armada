import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteChatConnection, enumerateChatLinks, enumerateChatPosts, getChatConnection, updateChatConnection } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ChatConnection, ChatLink } from 'armada-ai-client/types/models';
import ChatConnectForm from '../components/chat/ChatConnectForm';
import ChatLinksCard from '../components/chat/ChatLinksCard';
import ChatPeopleCard from '../components/chat/ChatPeopleCard';
import ChatPostsCard from '../components/chat/ChatPostsCard';
import ChatStep from '../components/chat/ChatStep';
import MyChatAccount from '../components/chat/MyChatAccount';
import SayHello from '../components/chat/SayHello';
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
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatAppUrl, chatHasWorked, chatRemedy, chatStateBadge, chatWaitsForFirstCall } from '../lib/chat';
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
  const [channels, setChannels] = useState<{ links: ChatLink[]; worked: boolean } | null>(null);
  const [wasSetUp, setWasSetUp] = useState(false);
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
    Promise.all([listAll((page) => enumerateChatLinks(page, { connectionId: id })), enumerateChatPosts({ maxResults: 100 }, { connectionId: id, state: 'Sent' })])
      .then(([links, posts]) => setChannels({ links: links.objects, worked: chatHasWorked(posts.objects, links.objects) })).catch(() => undefined);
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
  // Any change starts the connection at once, where Armada alone would wait some minutes after a refusal.
  const again = <button type="button" className="btn btn-sm" onClick={() => void change({}, t('Armada tries again.'))}>{t('Try again')}</button>;
  const teams = connection.provider === 'Teams';
  const works = connection.state === 'Connected';
  const steps = [linked === true, !!channels?.worked];
  const open = steps.indexOf(false);
  const stepState = (index: number) => (steps[index] ? 'done' : index === open ? 'open' : 'later');
  // Known only once the account and the channels were read; a connection that is off or broken is not "being set up".
  const setup = admin && works && channels !== null && linked !== null && !channels.worked;

  // Nothing came of it yet, so only its state matters.
  const fresh = !works && connection.enabled && linked === false && !channels?.worked;
  if (setup && !wasSetUp) setWasSetUp(true);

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
          {remedy === 'app' && <div className="chat-buttons"><a className="btn btn-sm btn-primary" href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the app in {{service}}', { service })}</a>{again}</div>}
          {remedy === 'address' && <Link className="btn btn-sm btn-primary" to="/server?tab=integrations&part=a2a">{t('Open the allowed addresses')}</Link>}
          {remedy === 'https' && (
            <div className="chat-buttons">
              <a className="btn btn-sm" href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the Teams Developer Portal')}</a>
              {again}
              {connection.delivery === 'Socket' && <button type="button" className="btn btn-sm" onClick={() => void change({ delivery: 'Https' }, t('{{name}} uses https now.', { name }))}>{t('Use https')}</button>}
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
            <ul id="chat-state-missing">{connection.missingPermissions.map((row) => <li key={row.permission}><code>{row.permission}</code>: {t(row.effect)}</li>)}</ul>
          </>
        )}
      </section>
      {setup && (
        <section className="card artifact-card" aria-labelledby="chat-setup">
          <h3 id="chat-setup">{t('Finish setting up')}</h3>
          <ol className="chat-steps">
            {/* Armada keeps nothing of a message that no channel link asks for, so the code is the first one it can hear from Teams. */}
            <ChatStep title={teams ? t('Set up the bot and send it a code') : t('Send a code to the app')} state={stepState(0)}>{teams && <TeamsAppSteps connection={connection} />}<MyChatAccount connection={connection} auto onLinked={setLinked} /></ChatStep>
            <ChatStep title={t('Say hello')} state={stepState(1)}>
              <SayHello connection={connection} links={channels?.links ?? []} onChanged={loadSteps} />
            </ChatStep>
          </ol>
        </section>
      )}
      {wasSetUp && !setup && works && channels?.worked && <p className="alert alert-success" role="status">{t('It works. To talk in a channel, or to follow a team there, choose Link a channel.')}</p>}
      <ChatLinksCard connection={connection} onChanged={loadSteps} />
      <div hidden={setup || fresh}><ChatPeopleCard connection={connection} withMine={!setup} onLinked={setLinked} /></div>
      {admin && !fresh && !(setup && open === 0) && <ChatPostsCard connectionId={connection.id} />}
      {editing && (
        <DialogShell open title={t('Edit {{name}}', { name })} onClose={() => setEditing(false)} subtitle={t('Armada connects again when you save.')}>
          <ChatConnectForm connection={connection} onCancel={() => setEditing(false)} onSaved={(saved) => { setEditing(false); setConnection(saved); pushToast('success', t('{{name}} is saved.', { name: saved.name })); }} />
        </DialogShell>
      )}
      <ConfirmDialog open={removing} title={t('Remove {{name}}?', { name })} message={t('Armada stops reading and posting there, and forgets its tokens, its channels and the linked accounts. Conversations stay.')} confirmLabel={t('Remove')} danger onConfirm={() => void remove()} onCancel={() => setRemoving(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
