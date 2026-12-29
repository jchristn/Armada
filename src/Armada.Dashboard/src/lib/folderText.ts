import type { ConversationFolder } from 'armada-ai-client/types/models';
import type { DropRefusal } from './conversationFolders';

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/** Why a folder or conversation cannot go somewhere. */
export function folderRefusal(t: Translate, refusal: DropRefusal): string {
  if (refusal === 'own-branch') return t('A folder cannot go into itself or into a folder inside it.');
  if (refusal === 'too-deep') return t('Folders go at most five levels deep.');
  if (refusal === 'other-executive') return t('These conversations are with another executive.');
  return '';
}

/** Whether deleting the folder deletes nothing but the folder. */
export function isFolderEmpty(folder: ConversationFolder): boolean {
  return folder.totalConversations + folder.totalArchived + folder.totalFolders === 0;
}

/** What deleting a folder takes with it. */
export function folderDeleteText(t: Translate, folder: ConversationFolder): string {
  const parts = [t('Delete the folder "{{name}}"?', { name: folder.name })];
  if (isFolderEmpty(folder)) return parts[0];
  parts.push(t('This deletes {{conversations}} conversations and {{folders}} subfolders in it.', { conversations: folder.totalConversations + folder.totalArchived, folders: folder.totalFolders }));
  if (folder.totalArchived > 0) parts.push(t('{{count}} of the conversations are archived.', { count: folder.totalArchived }));
  if (folder.totalPinned > 0) parts.push(t('{{count}} of the conversations are pinned.', { count: folder.totalPinned }));
  parts.push(t('There is no undo.'), t('Keep the conversations to move everything in the folder up one level instead.'));
  return parts.join(' ');
}
