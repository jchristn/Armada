import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, deleteChatLink, enumerateChatConnections, enumerateChatLinks, enumerateChatPosts, getLineage, testChatLink, updateChatLink } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ChatConnection, ChatLink, Employee } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { CHAT_PATH, chatChannelName, chatConnectionHref, chatIsFeed, chatPurposeText, chatSettingsText, DIRECT_CHANNEL, type ChatLinkStart } from '../../lib/chat';
import { lineageTitle } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ActionMenu from '../shared/ActionMenu';
import ConfirmDialog from '../shared/ConfirmDialog';
import { ErrorState } from '../shared/StateBlocks';
import ChatFeedThreads from './ChatFeedThreads';
import ChatLinkDialog from './ChatLinkDialog';
import './Chat.css';

const TEST_WAIT_MS = 1500;
const TEST_TRIES = 20;

interface Test { state: 'sending' | 'arrived' | 'slow' | 'failed'; reason?: string }

interface ChatLinksCardProps {
  /** Every channel of one connection. */
  connection?: ChatConnection;
  /** The channels of one employee: where people talk to it, and where its team is followed. */
  employee?: Pick<Employee, 'id' | 'name' | 'hasOffice'>;
  /** The channels where one piece of work is followed. */
  lineage?: { id: string; name: string };
  /** Every channel of the organization, on the Chat page. */
  all?: boolean;
  /** A channel was linked or a test arrived. */
  onChanged?: () => void;
}

/** The linked channels of a connection, an employee or a piece of work, each with a test, and the way to link another. */
export default function ChatLinksCard({ connection, employee, lineage, all = false, onChanged }: ChatLinksCardProps) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const admin = isAdmin || isTenantAdmin;
  const [connections, setConnections] = useState<ChatConnection[]>([]);
  const [links, setLinks] = useState<ChatLink[] | null>(null);
  const [works, setWorks] = useState<Record<string, string>>({});
  const [lost, setLost] = useState<Record<string, number>>({});
  const [tests, setTests] = useState<Record<string, Test>>({});
  const [reading, setReading] = useState<Record<string, boolean>>({});
  const [problem, setProblem] = useState('');
  const [adding, setAdding] = useState<ChatLinkStart | null>(null);
  const [editing, setEditing] = useState<ChatLink | null>(null);
  const [removing, setRemoving] = useState<ChatLink | null>(null);
  const alive = useRef(true);
  useEffect(() => { alive.current = true; return () => { alive.current = false; }; }, []);
  const connectionId = connection?.id;
  const employeeId = employee?.id;
  const lineageId = lineage?.id;

  const load = useCallback(async () => {
    try {
      const [places, rows] = await Promise.all([listAll(enumerateChatConnections), listAll((page) => enumerateChatLinks(page, { connectionId, employeeId }))]);
      setConnections(places.objects);
      const shown = lineageId ? rows.objects.filter((link) => link.lineageId === lineageId) : rows.objects;
      setLinks(shown);
      setProblem('');
      if (admin && connectionId && shown.length > 0) {
        const posts = await enumerateChatPosts({ maxResults: 100 }, { connectionId, state: 'Undelivered' });
        const counts: Record<string, number> = {};
        for (const post of posts.objects) if (post.linkId) counts[post.linkId] = (counts[post.linkId] ?? 0) + 1;
        setLost(counts);
      }
    } catch (err: unknown) {
      setProblem(apiErrorMessage(err, t('The linked channels could not be read.')));
    }
  }, [admin, connectionId, employeeId, lineageId, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['chat.'], () => void load());

  const employeeName = useEmployeeNames((links ?? []).map((link) => link.employeeId));
  const workIds = lineageId ? '' : [...new Set((links ?? []).map((link) => link.lineageId).filter((id): id is string => !!id))].sort().join('|');
  useEffect(() => {
    for (const id of workIds.split('|').filter(Boolean)) getLineage(id).then((read) => setWorks((current) => ({ ...current, [id]: lineageTitle(read.lineage, t) }))).catch(() => undefined);
  }, [workIds, t]);

  async function test(link: ChatLink) {
    const note = (value: Test) => { if (alive.current) setTests((current) => ({ ...current, [link.id]: value })); };
    note({ state: 'sending' });
    try {
      const sent = await testChatLink(link.id);
      for (let tries = 0; tries < TEST_TRIES && alive.current; tries++) {
        await new Promise((resolve) => setTimeout(resolve, TEST_WAIT_MS));
        const post = (await enumerateChatPosts({ maxResults: 100 }, { connectionId: link.connectionId })).objects.find((row) => row.id === sent.id);
        if (post?.state === 'Sent') { note({ state: 'arrived' }); onChanged?.(); return; }
        if (post?.state === 'Undelivered') { note({ state: 'failed', reason: post.error ?? '' }); onChanged?.(); return; }
      }
      note({ state: 'slow' });
    } catch (err: unknown) {
      note({ state: 'failed', reason: apiErrorMessage(err, t('The test could not be sent.')) });
    }
  }

  async function toggle(link: ChatLink) {
    try {
      await updateChatLink(link.id, { enabled: !link.enabled });
      pushToast('success', link.enabled ? t('{{name}} is off.', { name: chatChannelName(link, t) }) : t('{{name}} is on.', { name: chatChannelName(link, t) }));
      void load();
    } catch (err: unknown) {
      setProblem(apiErrorMessage(err, t('The link could not be changed.')));
    }
  }

  async function remove() {
    const link = removing;
    if (!link) return;
    setRemoving(null);
    try {
      await deleteChatLink(link.id);
      pushToast('warning', t('{{name}} is not linked any more.', { name: chatChannelName(link, t) }));
      void load();
      onChanged?.();
    } catch (err: unknown) {
      setProblem(apiErrorMessage(err, t('The link could not be removed.')));
    }
  }

  function purpose(link: ChatLink): string {
    const name = link.lineageId ? lineage?.name ?? works[link.lineageId] ?? link.lineageId : employee?.name ?? employeeName(link.employeeId) ?? link.employeeId ?? '';
    return chatPurposeText(link.kind, name, t);
  }

  function testText(link: ChatLink, result: Test): string {
    if (result.state === 'sending') return t('Sending the test...');
    if (result.state === 'arrived') return link.kind === 'Office' ? t('The test arrived. Mention the app in the channel to talk to {{name}}: the answer comes back in the thread.', { name: employee?.name ?? employeeName(link.employeeId) ?? '' }) : t('The test arrived in the channel.');
    if (result.state === 'slow') return t('The test still waits. It is posted as soon as the connection works.');
    return `${t('Not delivered')}. ${t(result.reason ?? '')}`;
  }

  const usable = connection ? [connection] : connections;
  // Without a service there is nothing to say on somebody else's page, and only an admin can change that.
  if (!connection && !all && (links === null ? !problem : links.length === 0 && !admin)) return null;
  const start: ChatLinkStart = lineage ? { kind: 'Lineage', lineageId: lineage.id } : employee ? { kind: employee.hasOffice ? 'Office' : 'TeamFeed', employeeId: employee.id } : {};
  return (
    <section className="card artifact-card" aria-labelledby="chat-links-card">
      <div className="authority-sections-head">
        <h3 id="chat-links-card">{connection || all ? t('Channels') : t('In Slack and Teams')}</h3>
        {admin && usable.length > 0 && (
          <div className="chat-buttons">
            <button type="button" className="btn btn-sm" onClick={() => setAdding(start)}>{t('Link a channel')}</button>
            {(all || employee?.hasOffice) && <button type="button" className="btn btn-sm" onClick={() => setAdding({ ...start, kind: 'TeamFeed' })}>{all ? t('Follow a team') : t('Follow its team')}</button>}
          </div>
        )}
      </div>
      {problem && <ErrorState message={problem} onRetry={() => void load()} />}
      {links?.length === 0 && (usable.length === 0
        ? <p className="text-dim">{t('Slack and Microsoft Teams are not connected.')} <Link to={CHAT_PATH}>{t('Open Chat')}</Link></p>
        : <p className="text-dim">{lineage ? t('No channel follows this work.') : employee ? t('No channel is linked to {{name}}.', { name: employee.name }) : t('No channel yet. Link one to talk to an executive there, or to follow a team.')}</p>)}
      {!!links?.length && (
        <ul className="chat-links">
          {links.map((link) => {
            const place = connections.find((row) => row.id === link.connectionId);
            const result = tests[link.id];
            return (
              <li key={link.id}>
                <div>
                  <strong>{chatChannelName(link, t)}</strong>: {purpose(link)}{!link.enabled && <> <span className="tag">{t('Off')}</span></>}
                  <div className="text-dim">{!connection && place && <><Link to={chatConnectionHref(place.id)}>{place.name}</Link> · </>}{chatSettingsText(link, t)}</div>
                  {link.hasOutsidePeople && <div className="text-dim">{t('People from outside read this channel. They can read everything that is posted here.')}</div>}
                  {!!lost[link.id] && !result && <div className="chat-field-problem">{t('{count, plural, one {# message was not delivered} other {# messages were not delivered}}', { count: lost[link.id] })}</div>}
                  <div role="status" className={result?.state === 'failed' ? 'chat-field-problem' : 'text-dim'}>{result && testText(link, result)}</div>
                </div>
                {admin && (
                  <div className="chat-actions">
                    {chatIsFeed(link.kind) ? <button type="button" className="btn btn-sm" onClick={() => void toggle(link)}>{link.enabled ? t('Turn off') : t('Turn on')}</button>
                      : link.channelId !== DIRECT_CHANNEL && link.enabled && <button type="button" className="btn btn-sm" onClick={() => void test(link)} disabled={result?.state === 'sending'} title={t('Post a short test message in the channel.')}>{t('Test|verb')}</button>}
                    <ActionMenu id={`chat-link-${link.id}`} triggerLabel={t('Actions for {{name}}', { name: chatChannelName(link, t) })} items={[
                      { label: 'Edit', onClick: () => setEditing(link) },
                      ...(!chatIsFeed(link.kind) ? [{ label: link.enabled ? 'Turn off' : 'Turn on', onClick: () => void toggle(link) }] : link.enabled ? [{ label: 'Send a test', onClick: () => void test(link) }] : []),
                      { label: 'Remove', danger: true, onClick: () => setRemoving(link) },
                    ]} />
                  </div>
                )}
                {admin && chatIsFeed(link.kind) && <details onToggle={(event) => { const { open } = event.currentTarget; setReading((current) => ({ ...current, [link.id]: open })); }}><summary>{t('Last threads')}</summary>{reading[link.id] && <ChatFeedThreads link={link} />}</details>}
              </li>
            );
          })}
        </ul>
      )}
      {(adding || editing) && (
        <ChatLinkDialog connections={usable} link={editing ?? undefined} start={adding ?? undefined} lineageName={lineage?.name} employeeName={employee?.name} onClose={() => { setAdding(null); setEditing(null); }}
          onSaved={(saved) => { setAdding(null); setEditing(null); pushToast('success', editing ? t('The link is saved.') : t('{{name}} is linked. Send a test to see that it works.', { name: chatChannelName(saved, t) })); void load(); onChanged?.(); }} />
      )}
      <ConfirmDialog open={!!removing} title={t('Remove {{name}}?', { name: removing ? chatChannelName(removing, t) : '' })} message={t('Armada stops reading and posting there. Conversations stay.')} confirmLabel={t('Remove')} danger onConfirm={() => void remove()} onCancel={() => setRemoving(null)} />
    </section>
  );
}
