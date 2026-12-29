import { useEffect, useRef, useState } from 'react';
import type { Conversation, Captain, CliPermissionPolicy, Harbor } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import ActionMenu, { type ActionMenuItem } from '../shared/ActionMenu';
import CliPermissionPolicySelect from '../cliPermissions/CliPermissionPolicySelect';
import { policyLabel, resolutionSummary } from '../../lib/cliPermissions';

/** The captain picker's id (the /captain command focuses it when a name is ambiguous). */
export const CAPTAIN_SELECT_ID = 'ask-captain-select';

interface AskConversationHeaderProps {
  thread: Conversation | null;
  captains: Captain[];
  /** Captain for a conversation that does not exist yet. */
  draftCaptainId: string;
  onDraftCaptainChange: (id: string) => void;
  onRename: (title: string) => void;
  onCaptainChange: (captainId: string | null) => void;
  onSummarize: () => void;
  onTogglePin: () => void;
  onToggleArchive: () => void;
  /** Let the owner and the members of the office read it, or stop that. */
  onToggleShared: () => void;
  /** Somebody else's conversation: its name and nothing to change. */
  guest?: boolean;
  onDelete: () => void;
  onOpenList: () => void;
  busy: boolean;
  /** The reply has not started: the captain can still be changed, and the reply moves with it. */
  waiting?: boolean;
  /** Set or clear (null) the conversation's CLI tool permission policy. */
  onCliPolicyChange?: (policy: CliPermissionPolicy | null) => void;
  /** The current user may choose Bypass (global or tenant admin). */
  canBypassCli?: boolean;
  /** Harbors the conversation can run on (the user's machines). */
  harbors?: Harbor[];
  /** Run the conversation on a Harbor ('' runs it on the Armada server). */
  onRunOnChange?: (harborId: string) => void;
  /** Set ('' clears) the folder the captain works in on the machine that runs the turn. */
  onWorkingDirectoryChange?: (folder: string) => void;
}

/**
 * Conversation header. The first row holds the editable title, Summarize, and an overflow menu (on narrow screens also a
 * button that opens the conversation list drawer); the second holds the settings, each a label above its control.
 */
export default function AskConversationHeader(props: AskConversationHeaderProps) {
  const { thread, captains, draftCaptainId, onDraftCaptainChange, onRename, onCaptainChange, onSummarize, onTogglePin, onToggleArchive, onToggleShared, guest, onDelete, onOpenList, busy, waiting, onCliPolicyChange, canBypassCli, harbors, onRunOnChange, onWorkingDirectoryChange } = props;
  const [folder, setFolder] = useState(thread?.workingDirectory ?? '');
  useEffect(() => { setFolder(thread?.workingDirectory ?? ''); }, [thread?.id, thread?.workingDirectory]);
  const { t } = useLocale();
  const [editing, setEditing] = useState(false);
  const [value, setValue] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => { if (editing) inputRef.current?.select(); }, [editing]);
  useEffect(() => { setEditing(false); }, [thread?.id]);

  function commit() {
    const next = value.trim();
    setEditing(false);
    if (thread && next && next !== thread.title) onRename(next);
  }

  const captainHelp = waiting
    ? t('This reply has not started. If you choose another captain, the reply moves there and later messages follow.')
    : t('The captain (AI agent) that answers in this conversation. Changing it applies to the next message. With any free captain, the executive takes one it may use. Locked while a reply is running.');
  const captainValue = thread ? (thread.captainId ?? '') : draftCaptainId;

  const cliPolicy = thread?.cliPermissionPolicy ?? null;
  const cliPolicySummary = resolutionSummary(t, thread?.cliPermission ? { ...thread.cliPermission, fallbackReason: null } : null);
  const cliPolicyHelp = t('How the captain CLI handles shell commands, file edits, and fetches that need permission in this conversation. Inherit uses the captain policy, then the server default.');
  const cliPolicyTitle = cliPolicySummary ? `${cliPolicyHelp} ${cliPolicySummary}` : cliPolicyHelp;
  // Only while the conversation inherits is the policy in force the one Inherit gives.
  const cliInheritLabel = cliPolicy === null && thread?.cliPermission
    ? `${t('Inherit')} (${policyLabel(t, thread.cliPermission.effective)})`
    : undefined;

  const overflow: ActionMenuItem[] = thread ? [
    { label: 'Rename', onClick: () => { setValue(thread.title || ''); setEditing(true); } },
    thread.pinned ? { label: 'Unpin', onClick: onTogglePin } : { label: 'Pin', onClick: onTogglePin },
    thread.archived ? { label: 'Unarchive', onClick: onToggleArchive } : { label: 'Archive', onClick: onToggleArchive },
    thread.shared
      ? { label: 'Stop sharing', title: 'Only you can read this conversation again.', onClick: onToggleShared }
      : { label: 'Share with the office', title: 'The people of this office can read this conversation and write in it. Only you can change it.', onClick: onToggleShared },
    { label: 'Delete', onClick: onDelete, danger: true },
  ] : [];

  return (
    <header className={thread ? 'ask-conv-header' : 'ask-conv-header is-new'}>
      <div className="ask-conv-header-main">
        <button type="button" className="btn btn-sm ask-open-list" onClick={onOpenList} aria-label={t('Show conversations')} title={t('Open the list of your conversations to switch, search, or start a new one.')}>
          &#9776; <span>{t('Conversations')}</span>
        </button>

        <div className="ask-conv-title-wrap">
          {editing && thread ? (
            <form onSubmit={(e) => { e.preventDefault(); commit(); }} className="ask-conv-title-form">
              <input
                ref={inputRef}
                value={value}
                maxLength={200}
                aria-label={t('Conversation title')}
                title={t('Type a new title and press Enter to save, or Escape to cancel. Up to 200 characters.')}
                onChange={(e) => setValue(e.target.value)}
                onBlur={commit}
                onKeyDown={(e) => { if (e.key === 'Escape') { e.preventDefault(); setEditing(false); } }}
              />
            </form>
          ) : (
            <h2 className="ask-conv-title">
              {thread && guest ? thread.title : thread ? (
                <button
                  type="button"
                  className="ask-conv-title-btn"
                  onClick={() => { setValue(thread.title || ''); setEditing(true); }}
                  title={t('Click to rename this conversation. The title shows in the conversation list.')}
                >
                  <span className="ask-conv-title-text" data-i18n-skip="true">{thread.title || t('New conversation')}</span>
                  <span className="ask-conv-title-edit" aria-hidden="true">&#9998;</span>
                </button>
              ) : t('New conversation')}
            </h2>
          )}
        </div>

        {!guest && thread && (
          <div className="ask-conv-actions">
            <button type="button" className="btn btn-sm" onClick={onSummarize} title={t('Ask the captain to post a short summary of this conversation. The summary also stands in for older messages the captain no longer sees each turn.')}>
              {t('Summarize')}
            </button>
            <ActionMenu id="ask-conversation-menu" items={overflow} triggerLabel={t('More conversation actions')} />
          </div>
        )}
      </div>

      {!guest && <div className="ask-conv-controls">
        <label className="ask-conv-field" title={captainHelp}>
          <span className="ask-conv-field-label">{t('Captain')}</span>
          <select
            id={CAPTAIN_SELECT_ID}
            value={captainValue}
            disabled={busy && !waiting}
            title={captainHelp}
            onChange={(e) => (thread ? onCaptainChange(e.target.value || null) : onDraftCaptainChange(e.target.value))}
            aria-label={t('Captain')}
          >
            <option value="">{t('Any free captain')}</option>
            {captains.map((c) => <option key={c.id} value={c.id}>{c.name}{c.model || c.runtime ? ` (${c.model || c.runtime})` : ''}</option>)}
          </select>
        </label>

        {thread && onCliPolicyChange && (
          <div className="ask-conv-field" title={cliPolicyTitle}>
            <span className="ask-conv-field-label">{t('CLI tools')}</span>
            <CliPermissionPolicySelect
              value={cliPolicy}
              onChange={onCliPolicyChange}
              allowBypass={!!canBypassCli}
              inheritLabel={cliInheritLabel}
              ariaLabel={t('CLI tools')}
              title={cliPolicyTitle}
              ariaDescribedBy={cliPolicySummary ? 'ask-cli-policy-effective' : undefined}
            />
            {cliPolicySummary && <span id="ask-cli-policy-effective" className="sr-only" data-testid="ask-cli-policy-effective">{cliPolicySummary}</span>}
          </div>
        )}

        {thread && onRunOnChange && (
          <label className="ask-conv-field" title={t('Where the captain runs: a Harbor runs it on that machine, so it sees that machine\'s files; the Armada server runs it on the server.')}>
            <span className="ask-conv-field-label">{t('Run on')}</span>
            <select value={thread.harborId ?? ''} disabled={busy} onChange={(e) => onRunOnChange(e.target.value)} aria-label={t('Run on')}>
              <option value="">{t('Armada server')}</option>
              {(harbors ?? []).map((h) => <option key={h.id} value={h.id}>{t('Harbor')}: {h.name}{String(h.connectionStatus) === 'Connected' ? '' : ` (${String(h.connectionStatus ?? 'offline').toLowerCase()})`}</option>)}
            </select>
          </label>
        )}

        {thread && onWorkingDirectoryChange && (
          <label className="ask-conv-field" title={t('The folder the captain works in on the machine that runs the turn (~ is that machine\'s home). Empty uses a temporary folder.')}>
            <span className="ask-conv-field-label">{t('Folder')}</span>
            <input
              value={folder}
              placeholder={t('temporary folder')}
              disabled={busy}
              onChange={(e) => setFolder(e.target.value)}
              onBlur={() => { if (folder.trim() !== (thread.workingDirectory ?? '')) onWorkingDirectoryChange(folder.trim()); }}
              onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); (e.target as HTMLInputElement).blur(); } }}
              aria-label={t('Folder')}
            />
          </label>
        )}
      </div>}
    </header>
  );
}
