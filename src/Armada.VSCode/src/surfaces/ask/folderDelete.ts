/*
 * Deleting a folder of the Conversations view: the question with what is in it, the progress of a large one, and what is left
 * when not everything went.
 */

import * as vscode from 'vscode';
import { deleteConversationFolder, getConversationFolder } from 'armada-ai-client';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { deleteWholeFolder } from '@dashboard/lib/conversationFolders';
import { t, tf } from '../../i18n';
import { attempt, FAILED } from './conversationMoves';
import type { ConversationsStore } from './conversationsStore';

/** Everything the question says below its first line; empty for an empty folder. */
export function deleteDetail(folder: ConversationFolder): string {
  const conversations = folder.totalConversations + folder.totalArchived;
  if (!conversations && !folder.totalFolders) return '';
  return [
    tf('This deletes {{conversations}} conversations and {{folders}} subfolders in it.', { conversations, folders: folder.totalFolders }),
    folder.totalArchived ? tf('{{count}} of the conversations are archived.', { count: folder.totalArchived }) : '',
    folder.totalPinned ? tf('{{count}} of the conversations are pinned.', { count: folder.totalPinned }) : '',
    t('There is no undo.'),
    t('Keep the conversations to move everything in the folder up one level instead.'),
  ].filter(Boolean).join(' ');
}

/**
 * Asks, then deletes a folder with everything in it, or only the folder.
 * @returns True when the folder is gone.
 */
export async function deleteFolder(store: ConversationsStore, folderId: string): Promise<boolean> {
  let gone = false;
  await attempt(t(FAILED.delete), async () => {
    // Read again, so the question counts what is there now.
    const folder = await getConversationFolder(folderId);
    const detail = deleteDetail(folder);
    const everything = t(detail ? 'Delete everything' : 'Delete');
    const keep = t('Keep the conversations');
    const answer = await vscode.window.showWarningMessage(tf('Delete the folder "{{name}}"?', { name: folder.name }), { modal: true, detail }, ...(detail ? [everything, keep] : [everything]));
    if (answer !== everything && answer !== keep) return;
    try {
      const result = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: `Armada: ${t('Delete folder')}` }, (progress) =>
        deleteWholeFolder(() => deleteConversationFolder(folderId, answer === keep), (deleted, remaining) => progress.report({ message: tf('Deleted {{deleted}} conversations, {{remaining}} left.', { deleted, remaining }) })));
      gone = result.complete;
      if (!gone) void vscode.window.showWarningMessage(`Armada: ${tf('Not everything went: {{count}} conversations could not be deleted, so the folder is still there.', { count: result.remainingConversations })}`);
    } finally {
      await store.reload();
    }
  });
  return gone;
}
