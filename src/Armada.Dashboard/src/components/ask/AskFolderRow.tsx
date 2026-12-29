import type { HTMLAttributes } from 'react';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { MAX_FOLDER_NAME } from '../../lib/conversationFolders';
import ActionMenu, { type ActionMenuItem } from '../shared/ActionMenu';
import AskNameForm from './AskNameForm';

interface AskFolderRowProps {
  /** The folder, or null while a new one gets its name. */
  folder: ConversationFolder | null;
  depth: number;
  expanded: boolean;
  /** The open conversation is in here, out of sight. */
  holdsSelected?: boolean;
  renaming: boolean;
  menu: ActionMenuItem[];
  className?: string;
  rowProps?: HTMLAttributes<HTMLLIElement>;
  onToggle?: () => void;
  onNamed: (name: string | null) => void;
}

/** One folder in the list, with the conversations and unread messages in it and below it. */
export default function AskFolderRow({ folder, depth, expanded, holdsSelected, renaming, menu, className, rowProps, onToggle, onNamed }: AskFolderRowProps) {
  const { t } = useLocale();
  const name = folder?.name ?? '';
  const unread = folder?.totalUnread ?? 0;
  const count = folder?.totalConversations ?? 0;
  return (
    <li
      {...rowProps}
      data-row-key={folder?.id ?? 'new-folder'}
      // Names are a person's words, and every other text here is translated already.
      data-i18n-skip="true"
      className={`ask-thread-item ask-folder-item${holdsSelected ? ' is-selected' : ''}${unread > 0 ? ' is-unread' : ''}${className ?? ''}`}
      style={depth > 1 ? { paddingInlineStart: `${(depth - 1) * 0.9}rem` } : undefined}
    >
      {renaming ? (
        <div className="ask-folder-naming">
          <span className="folder-icon" aria-hidden="true" />
          <AskNameForm
            initial={name}
            maxLength={MAX_FOLDER_NAME}
            label={t('Folder name')}
            title={t('Type a name and press Enter to save, or Escape to cancel. Up to 100 characters.')}
            onDone={onNamed}
          />
        </div>
      ) : folder && (
        <button
          type="button"
          data-thread-row
          data-folder-row={folder.id}
          className="ask-thread-row ask-folder-row"
          aria-expanded={expanded}
          aria-label={t('Folder {{name}}, {{count}} conversations', { name, count }) + (unread > 0 ? `, ${t('{{count}} unread', { count: unread })}` : '')}
          onClick={onToggle}
          title={name}
        >
          <span className="ask-folder-chevron" aria-hidden="true" />
          <span className="folder-icon" aria-hidden="true" />
          <span className="ask-thread-name">{name}</span>
          {unread > 0 && <span className="ask-unread-badge" aria-hidden="true" title={t('{{count}} unread', { count: unread })}>{unread > 99 ? '99+' : unread}</span>}
          <span className="ask-folder-count text-dim" aria-hidden="true">{count}</span>
        </button>
      )}
      {folder && !renaming && <ActionMenu id={`ask-folder-${folder.id}`} items={menu} triggerLabel={t('Folder actions for {{name}}', { name })} />}
    </li>
  );
}
