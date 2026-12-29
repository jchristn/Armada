import type { HTMLAttributes } from 'react';
import type { Conversation } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import ActionMenu, { type ActionMenuItem } from '../shared/ActionMenu';
import { isThreadReplying, isThreadWorking, type ThreadActivityMap } from '../../lib/askThreads';
import AskNameForm from './AskNameForm';

interface AskThreadRowProps {
  thread: Conversation;
  /** Level in the list, 1 outside folders. */
  depth: number;
  /** Path of its folder, on search results. */
  path?: string;
  selected: boolean;
  checked: boolean;
  sharedList: boolean;
  activity: ThreadActivityMap;
  renaming: boolean;
  menu: ActionMenuItem[];
  className?: string;
  rowProps?: HTMLAttributes<HTMLLIElement>;
  onSelect: () => void;
  onToggleSelected: (selected: boolean) => void;
  onRenamed: (title: string | null) => void;
}

/** One conversation in the list. */
export default function AskThreadRow({
  thread, depth, path, selected, checked, sharedList, activity, renaming, menu, className, rowProps, onSelect, onToggleSelected, onRenamed,
}: AskThreadRowProps) {
  const { t, formatRelativeTime } = useLocale();
  const working = isThreadWorking(thread, activity);
  const replying = isThreadReplying(thread, activity);
  const unread = selected || sharedList ? 0 : (thread.unreadCount ?? 0);
  const title = thread.title || t('New conversation');
  return (
    <li
      {...rowProps}
      data-row-key={thread.id}
      // Titles are a person's words, and every other text here is translated already.
      data-i18n-skip="true"
      className={`ask-thread-item${selected ? ' is-selected' : ''}${unread > 0 ? ' is-unread' : ''}${className ?? ''}`}
      style={depth > 1 ? { paddingInlineStart: `${(depth - 1) * 0.9}rem` } : undefined}
    >
      {!sharedList && <label className="ask-thread-select" onClick={(e) => e.stopPropagation()}>
        <input
          type="checkbox"
          checked={checked}
          aria-label={t('Select {{title}}', { title })}
          onClick={(e) => e.stopPropagation()}
          onChange={(e) => onToggleSelected(e.target.checked)}
        />
      </label>}
      {renaming ? (
        <AskNameForm
          initial={thread.title || ''}
          maxLength={200}
          label={t('Conversation title')}
          title={t('Type a new title and press Enter to save, or Escape to cancel. Up to 200 characters.')}
          onDone={onRenamed}
        />
      ) : (
        <button type="button" data-thread-row className="ask-thread-row" aria-current={selected ? 'page' : undefined} onClick={onSelect} title={title}>
          <span className="ask-thread-row-top">
            {thread.pinned && <span className="ask-thread-pin" aria-label={t('Pinned')} title={t('Pinned: kept at the top of the list and never archived or deleted automatically.')}>&#128204;</span>}
            <span className="ask-thread-name">{title}</span>
            {unread > 0 && (
              <span className="ask-unread-badge" aria-label={t('{{count}} unread', { count: unread })} title={t('{{count}} new messages since you last opened this conversation.', { count: unread })}>
                {unread > 99 ? '99+' : unread}
              </span>
            )}
          </span>
          {path && <span className="ask-thread-path text-dim"><span className="folder-icon" aria-hidden="true" />{path}</span>}
          <span className="ask-thread-row-bottom text-dim">
            {working && (
              <span className="ask-thread-working" title={t('Work started from this conversation, such as a voyage or fleet action run, is still running.')}>
                <span className="ask-live-dot" aria-hidden="true" />
                {t('Working')}
              </span>
            )}
            {!working && replying && <span className="ask-thread-working" title={t('The captain is writing a reply in this conversation.')}>{t('Replying...')}</span>}
            {thread.shared && !sharedList && <span className="ask-thread-archived-tag" title={t('The people of this office can read it and write in it.')}>{t('Shared')}</span>}
            {sharedList && thread.userName && <span className="ask-thread-archived-tag" title={t('Shared by {{name}}', { name: thread.userName })}>{thread.userName}</span>}
            {thread.archived && <span className="ask-thread-archived-tag" title={t('Archived: hidden from the list unless Show archived is on. Unarchive it from its menu.')}>{t('Archived')}</span>}
            <span className="ask-thread-time">
              {thread.lastMessageUtc ? formatRelativeTime(thread.lastMessageUtc) : ''}
            </span>
          </span>
        </button>
      )}
      {!sharedList && <ActionMenu id={`ask-thread-${thread.id}`} items={menu} triggerLabel={t('Actions for {{title}}', { title })} />}
    </li>
  );
}
