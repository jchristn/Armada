/*
 * Dragging in the Conversations view: one or several folders and conversations, onto a folder, a conversation, an executive
 * or the empty area. Off during a search and with an Admiral that has no folders.
 */

import * as vscode from 'vscode';
import type { DragItem } from '@dashboard/lib/conversationFolders';
import { dragItems, dropTargetOf, executiveOf, moveItems } from './conversationMoves';
import type { ConversationsNode } from './conversationNodes';
import type { ConversationsStore } from './conversationsStore';

/** VS Code's name for a drag from this view: the view id in lower case. */
export const CONVERSATIONS_MIME = 'application/vnd.code.tree.armadaconversations';

export class ConversationsDragController implements vscode.TreeDragAndDropController<ConversationsNode> {
  public readonly dragMimeTypes = [CONVERSATIONS_MIME];
  public readonly dropMimeTypes = [CONVERSATIONS_MIME];
  private readonly _Store: ConversationsStore;

  public constructor(store: ConversationsStore) {
    this._Store = store;
  }

  public handleDrag(source: readonly ConversationsNode[], dataTransfer: vscode.DataTransfer): void {
    if (!this.enabled) return;
    const items = dragItems(this._Store.list, source);
    if (items.length) dataTransfer.set(CONVERSATIONS_MIME, new vscode.DataTransferItem(items));
  }

  public async handleDrop(target: ConversationsNode | undefined, dataTransfer: vscode.DataTransfer): Promise<void> {
    const items = dataTransfer.get(CONVERSATIONS_MIME)?.value as DragItem[] | undefined;
    if (!this.enabled || !Array.isArray(items)) return;
    await moveItems(this._Store, items, dropTargetOf(target), executiveOf(target));
  }

  private get enabled(): boolean {
    return this._Store.hasFolders && !this._Store.search;
  }
}
