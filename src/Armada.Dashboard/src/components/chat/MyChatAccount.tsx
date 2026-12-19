import { useCallback, useEffect, useRef, useState } from 'react';
import { apiErrorMessage, createChatLinkCode, enumerateChatPeople, unlinkChatPerson } from 'armada-ai-client';
import type { ChatConnection, ChatLinkCodeResult, ChatPerson } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { CHAT_PROVIDER_TEXT } from '../../lib/chat';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import CopyButton from '../shared/CopyButton';
import OpenInChat from './OpenInChat';
import './Chat.css';

interface MyChatAccountProps {
  connection: ChatConnection;
  /** Say nothing once it is linked: a list beside it shows the account. */
  onlyWhenMissing?: boolean;
  /** Make the code without being asked, as a step of the setup does. */
  auto?: boolean;
  onLinked?: (linked: boolean) => void;
}

/** The signed-in person's account in one chat service: linked as whom, or a code that links it. */
export default function MyChatAccount({ connection, onlyWhenMissing, auto = false, onLinked }: MyChatAccountProps) {
  const { t, locale } = useLocale();
  const { user } = useAuth();
  const userId = user?.user?.id;
  const [accounts, setAccounts] = useState<ChatPerson[] | null>(null);
  const [code, setCode] = useState<ChatLinkCodeResult | null>(null);
  const [expired, setExpired] = useState(false);
  const asked = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    if (!userId) return;
    try {
      const mine = (await enumerateChatPeople({ maxResults: 20 }, { connectionId: connection.id, userId })).objects.filter((person) => person.userId === userId);
      setAccounts(mine);
      if (mine.length > 0) setCode(null);
      onLinked?.(mine.length > 0);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Your chat account could not be read.')));
    }
  }, [connection.id, userId, onLinked, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['chat.'], () => void load(), (message) => (message.data as { kind?: string } | undefined)?.kind === 'Person');

  async function act(work: () => Promise<unknown>) {
    try {
      setBusy(true);
      setError('');
      await work();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('That did not work.')));
    } finally {
      setBusy(false);
    }
  }

  useEffect(() => {
    setExpired(false);
    if (!code) return undefined;
    const timer = setTimeout(() => setExpired(true), Math.max(0, Date.parse(code.expiresUtc) - Date.now()));
    return () => clearTimeout(timer);
  }, [code]);

  const getCode = () => act(async () => setCode(await createChatLinkCode(connection.id)));
  const missing = auto && accounts?.length === 0 && connection.state === 'Connected';
  useEffect(() => {
    if (!missing || asked.current) return;
    asked.current = true;
    void getCode();
  });

  if (onlyWhenMissing && !error && (accounts === null || accounts.length > 0)) return null;
  const service = CHAT_PROVIDER_TEXT[connection.provider];
  const command = code ? `link ${code.code}` : '';
  return (
    <div className="chat-choice">
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      {accounts?.map((person) => (
        <div key={person.id} className="chat-buttons" style={{ alignItems: 'center' }}>
          <span>{t('Linked as {{name}}', { name: person.accountName || person.accountId })}</span>
          <button type="button" className="btn btn-sm" disabled={busy} onClick={() => void act(async () => { await unlinkChatPerson(person.id); await load(); })} title={t('What this account writes counts as text from a stranger at once.')}>{t('Unlink')}</button>
        </div>
      ))}
      {accounts?.length === 0 && !code && !(auto && busy) && (
        <>
          <p className="text-dim">{t('Link your chat account. Until then, Armada treats what you write there as text from a stranger.')}</p>
          <div><button type="button" className="btn btn-sm" disabled={busy || connection.state !== 'Connected'} onClick={() => void getCode()}>{t('Get a code')}</button></div>
          {connection.state !== 'Connected' && <p className="text-dim">{t('This works once the connection does.')}</p>}
        </>
      )}
      {code && expired && <div role="status"><p>{t('The code ran out.')}</p><button type="button" className="btn btn-sm" disabled={busy} onClick={() => void getCode()}>{t('Get a new code')}</button></div>}
      {code && !expired && (
        <div role="status" className="chat-choice">
          <span>{t('Send this to the app in {{service}}, as a direct message:', { service })}</span>
          <span className="chat-code"><code>{command}</code> <CopyButton text={command} /></span>
          <OpenInChat connection={connection} />
          <span className="text-dim">{t('It tells Armada who you are. It works until {{time}}.', { time: new Date(code.expiresUtc).toLocaleTimeString(locale, { hour: 'numeric', minute: '2-digit' }) })}</span>
        </div>
      )}
    </div>
  );
}
