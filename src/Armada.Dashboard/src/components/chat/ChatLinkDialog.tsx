import { useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, checkChatChannel, createChatLink, enumerateLineages, updateChatLink } from 'armada-ai-client';
import type { ChatChannelCheck, ChatConnection, ChatLink, Employee, Lineage } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { CHAT_ANSWER_CHOICES, CHAT_ANSWER_TEXT, CHAT_KIND_TEXT, CHAT_LISTEN_TEXT, CHAT_PROVIDER_TEXT, CHAT_SHOW_TEXT, chatChannelId, chatChannelName, chatChannelProblem, chatIsFeed, chatKinds, chatLinkBody, chatLinkForm, chatLinkProblem, DIRECT_CHANNEL, type ChatLinkForm, type ChatLinkStart } from '../../lib/chat';
import { listWorkingEmployees } from '../../lib/employees';
import { lineageTitle } from '../../lib/lineages';
import { isRemote } from '../../lib/remoteAgents';
import { userLabel, useUsers } from '../../lib/useUserNames';
import ChatThreadSample from './ChatThreadSample';
import ChoiceList from '../executives/ChoiceList';
import DialogShell from '../shared/DialogShell';
import './Chat.css';

const CHECK_DELAY_MS = 400;

interface ChatLinkDialogProps {
  connections: readonly ChatConnection[];
  /** The stored link, when one is changed. */
  link?: ChatLink;
  /** What the page that opened it knows already. */
  start?: ChatLinkStart;
  /** The piece of work of `start`, which may not be among the open ones. */
  lineageName?: string;
  /** The employee of `start`. With it nobody is asked for the employee again. */
  employeeName?: string;
  onClose: () => void;
  onSaved: (link: ChatLink) => void;
}

/** Link a channel in three questions: which one, what for, how much. The last one is answered safely already. */
export default function ChatLinkDialog({ connections, link, start, lineageName, employeeName, onClose, onSaved }: ChatLinkDialogProps) {
  const { t } = useLocale();
  const users = useUsers();
  const [form, setForm] = useState<ChatLinkForm>(() => chatLinkForm(link, { connectionId: connections.length === 1 ? connections[0].id : undefined, ...start }));
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [lineages, setLineages] = useState<Lineage[]>([]);
  const [check, setCheck] = useState<ChatChannelCheck | null>(null);
  const [asked, setAsked] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<ChatLinkForm>) => setForm((current) => ({ ...current, ...part }));
  const connection = connections.find((row) => row.id === form.connectionId);
  const provider = connection?.provider;
  // A page that says what is followed leaves one question: in which channel.
  const followed = !link && start?.kind === 'TeamFeed' ? employeeName : !link && start?.kind === 'Lineage' ? lineageName : undefined;
  const problem = chatLinkProblem(form, provider, !!link);
  const feed = chatIsFeed(form.kind);
  const startsFeed = !link && !!start?.kind && chatIsFeed(start.kind);
  const startsWith = !link && !!start?.employeeId && !!employeeName;
  // A feed shows what employees say to each other, and Armada refuses it where strangers read.
  const strangers = feed && !!check?.hasOutsidePeople;
  const channelProblem = !link && !form.direct && provider ? chatChannelProblem(provider, form.channel) : null;

  useEffect(() => {
    listWorkingEmployees().then((rows) => setEmployees(rows.filter((employee) => !isRemote(employee)).sort((a, b) => a.name.localeCompare(b.name)))).catch(() => undefined);
    if (!link) enumerateLineages({ status: 'Open', order: 'CreatedDescending', maxResults: 50 }).then((page) => setLineages(page.objects)).catch(() => undefined);
  }, [link]);

  // The service says whether the channel is there and the app is in it, before anything is linked.
  const channelId = !link && !form.direct && provider ? chatChannelId(provider, form.channel) : null;
  const { connectionId } = form;
  useEffect(() => {
    setCheck(null);
    if (!channelId) return undefined;
    let active = true;
    const ask = () => checkChatChannel(connectionId, channelId).then((answer) => { if (active) setCheck(answer); }).catch((err: unknown) => { if (active && channelId.startsWith('#')) setCheck({ ready: false, message: apiErrorMessage(err, t('The channel could not be checked.')) } as ChatChannelCheck); });
    const timer = setTimeout(() => void ask(), CHECK_DELAY_MS);
    return () => { active = false; clearTimeout(timer); };
  }, [channelId, connectionId, asked]);

  const choices = employees.filter((employee) => (form.kind === 'Office' ? employee.hasOffice : employee.hasOffice || employee.duties.includes('Manage')));
  const executive = employeeName ?? employees.find((employee) => employee.id === form.employeeId)?.name;

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      const body = chatLinkBody(form, provider, !!link);
      onSaved(link ? await updateChatLink(link.id, body) : await createChatLink(body));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The channel could not be linked.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={link ? t('Edit {{name}}', { name: chatChannelName(link, t) }) : !followed ? (startsFeed && form.kind === 'TeamFeed' ? t('Follow a team') : t('Link a channel')) : feed && form.kind === 'TeamFeed' ? t('Follow the team of {{name}}', { name: followed }) : t('Follow "{{name}}"', { name: followed })} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          {problem && !channelProblem && <span className="text-dim">{t(problem)}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="chat-link-form" className="btn btn-primary" disabled={!!problem || busy || !!check?.linkId || strangers}>{busy ? t('Saving...') : link ? t('Save') : t('Link it')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="chat-link-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        {!link && connections.length > 1 && (
          <label className="form-field"><span>{t('Connection')}</span>
            <select value={form.connectionId} onChange={(event) => change({ connectionId: event.target.value })} disabled={busy}>
              <option value="">{t('Choose a connection')}</option>
              {connections.map((row) => <option key={row.id} value={row.id}>{row.name} ({CHAT_PROVIDER_TEXT[row.provider]})</option>)}
            </select>
          </label>
        )}
        {!link && (
          <fieldset className="form-fieldset choice-list">
            <legend className={startsFeed ? 'sr-only' : undefined}>{t('Which channel?')}</legend>
            <div className="chat-choice">
              {!startsFeed && <label className="checkbox-row"><input type="radio" name="chat-where" checked={!form.direct} onChange={() => change({ direct: false })} disabled={busy} /> <span>{t('A channel')}</span></label>}
              {!form.direct && (
                <div className="form-field chat-field">
                  <label htmlFor="chat-channel">{provider === 'Slack' ? t('Name or link of the channel') : t('Link of the channel')}</label>
                  <input id="chat-channel" aria-describedby="chat-channel-help" type="text" value={form.channel} onChange={(event) => change({ channel: event.target.value })} disabled={busy || !provider} spellCheck={false} aria-invalid={!!channelProblem}
                    placeholder={provider === 'Teams' ? 'https://teams.microsoft.com/l/channel/...' : '#builds'} />
                  <span id="chat-channel-help" className={channelProblem ? 'chat-field-problem' : 'text-dim'} role="status">{channelProblem ? t(channelProblem)
                    : provider === 'Teams' ? t('In Teams: More options on the channel, Get link to channel. The app has to be installed in its team.') : t('In Slack: right-click the channel, Copy, Copy link. Its name works too, such as #builds. Invite the app to the channel first.')}</span>
                  <div role="status">
                    {check && <p className={check.ready ? 'text-dim' : 'alert alert-warning'}>{check.name && <><strong>#{check.name}</strong> </>}{t(check.message)} {!check.ready && <button type="button" className="btn btn-sm" onClick={() => setAsked((count) => count + 1)}>{t('Check again')}</button>}</p>}
                    {strangers && <p className="alert alert-warning">{t('People from outside read this channel, and employees would talk in front of them. Choose a channel that only your own people read.')}</p>}
                  </div>
                </div>
              )}
              {!startsFeed && <label className="checkbox-row"><input type="radio" name="chat-where" checked={form.direct} disabled={busy}
                onChange={() => change({ direct: true, ...(chatKinds(true).includes(form.kind) ? {} : { kind: 'Office' }) })} /> <span>{t('Direct messages to the app')}</span></label>}
            </div>
          </fieldset>
        )}
        {!link && !start?.kind && (
          <fieldset className="form-fieldset choice-list">
            <legend>{t('What is it for?')}</legend>
            <div className="chat-choice">
              {chatKinds(form.direct).map((kind) => (
                <label key={kind} className="checkbox-row"><input type="radio" name="chat-kind" checked={form.kind === kind} onChange={() => change({ kind, employeeId: '', lineageId: '' })} disabled={busy} />
                  <span><strong>{t(CHAT_KIND_TEXT[kind].name)}</strong> <span className="text-dim">{t(CHAT_KIND_TEXT[kind].detail)}</span></span></label>
              ))}
            </div>
          </fieldset>
        )}
        {!startsWith && (form.kind === 'Office' || form.kind === 'TeamFeed') && (
          <label className="form-field"><span>{form.kind === 'Office' ? t('Executive') : t('Manager')}</span>
            <select value={form.employeeId} onChange={(event) => change({ employeeId: event.target.value })} disabled={busy}>
              <option value="">{form.kind === 'Office' ? t('Choose an executive') : t('Choose a manager')}</option>
              {choices.map((employee) => <option key={employee.id} value={employee.id}>{employee.title ? `${employee.name} (${employee.title})` : employee.name}</option>)}
            </select>
          </label>
        )}
        {form.kind === 'Lineage' && !link && !followed && (
          <label className="form-field"><span>{t('Piece of work')}</span>
            <select value={form.lineageId} onChange={(event) => change({ lineageId: event.target.value })} disabled={busy}>
              <option value="">{t('Choose a piece of work')}</option>
              {form.lineageId && !lineages.some((row) => row.id === form.lineageId) && <option value={form.lineageId}>{lineageName ?? form.lineageId}</option>}
              {lineages.map((row) => <option key={row.id} value={row.id}>{lineageTitle(row, t)}</option>)}
            </select>
          </label>
        )}
        {feed && <ChatThreadSample />}
        <details open={!!link || undefined}>
          <summary>{t('How much')}<span className="text-dim"> {t('The safe answers are chosen already.')}</span></summary>
          <div className="form-stack" style={{ marginTop: '0.75rem' }}>
            {form.kind === 'Office' && !form.direct && (
              <label className="form-field"><span>{t('It listens to')}</span>
                <select value={form.listen} onChange={(event) => change({ listen: event.target.value as ChatLinkForm['listen'] })} disabled={busy}>{(['Mentions', 'Everything'] as const).map((value) => <option key={value} value={value}>{t(CHAT_LISTEN_TEXT[value])}</option>)}</select>
                {form.listen === 'Everything' && <small className="text-dim">{t('It reads the channel a few messages at a time and decides itself whether to answer. Only a mention or a reply in its thread is said to it directly.')}</small>}
              </label>
            )}
            <label className="form-field"><span>{t('It shows')}</span>
              <select value={form.show} onChange={(event) => change({ show: event.target.value as ChatLinkForm['show'] })} disabled={busy}>{(['Summaries', 'Full'] as const).map((value) => <option key={value} value={value}>{t(CHAT_SHOW_TEXT[value])}</option>)}</select>
            </label>
            {form.kind !== 'NeedsYou' && (
              <label className="form-field"><span>{t('Who may write')}</span>
                <select value={form.posters} onChange={(event) => change({ posters: event.target.value as ChatLinkForm['posters'] })} disabled={busy}>
                  <option value="LinkedPeople">{feed ? t('Everybody who linked an account') : executive ? t('Everybody who linked an account and may talk to {{name}}', { name: executive }) : t('Everybody who linked an account and may talk to the executive')}</option>
                  <option value="NamedPeople">{t('Only these people')}</option>
                </select>
              </label>
            )}
            {form.kind === 'NeedsYou' && (
              <div className="form-field">
                <ChoiceList legend={t('Answered in chat')} choices={CHAT_ANSWER_CHOICES.map((kind) => ({ id: kind, name: t(CHAT_ANSWER_TEXT[kind].name), note: t('Buttons: {{answers}}', { answers: t(CHAT_ANSWER_TEXT[kind].answers) }) }))}
                  selected={form.answerKinds} onChange={(answerKinds) => change({ answerKinds })} empty="" />
                <small className="text-dim">{t('Nobody can answer from chat unless you choose a kind here. Chat can turn something down or try it again; every approval stays in Armada.')}</small>
              </div>
            )}
            {form.posters === 'NamedPeople' && <ChoiceList legend={t('People')} choices={users.map((user) => ({ id: user.id, name: userLabel(user) }))} selected={form.userIds} onChange={(userIds) => change({ userIds })} empty={t('No people to choose.')} />}
            {form.kind === 'Office' && !form.direct && (
              <label className="checkbox-row"><input type="checkbox" checked={form.outsidersMayWake} onChange={(event) => change({ outsidersMayWake: event.target.checked })} disabled={busy} /> <span>{t('People who have not linked an account may wake it')} <span className="text-dim">{t('It reads what they write as information, never as an order.')}</span></span></label>
            )}
            {!feed && !form.direct && link?.channelId !== DIRECT_CHANNEL && (
              <label className="checkbox-row"><input type="checkbox" checked={form.hasOutsidePeople} onChange={(event) => change({ hasOutsidePeople: event.target.checked })} disabled={busy} /> <span>{t('People from outside the organization read this channel')}</span></label>
            )}
            {!feed && (form.hasOutsidePeople || check?.hasOutsidePeople) && <p className="alert alert-warning" role="note">{t('They can read everything that is posted here.')}</p>}
          </div>
        </details>
      </form>
    </DialogShell>
  );
}
