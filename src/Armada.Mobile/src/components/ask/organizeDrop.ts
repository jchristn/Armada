import { buildFolderRows, childFolders, type DragItem, type DropTarget, type FolderList, type FolderListRow } from '@dashboard/lib/conversationFolders';

/** The rows of Organize: those of the list, and one that stands for the place outside folders. */
export type OrganizeRow = FolderListRow | { kind: 'outside'; key: string; depth: number };

/** Where a row would land: a line above a row, or a frame around the row that takes it in. */
export interface DropMark {
  kind: 'line' | 'frame';
  index: number;
  depth: number;
}

export interface DropPlace {
  target: DropTarget;
  mark: DropMark;
}

export function organizeRows(list: FolderList, peek: ReadonlySet<string>): OrganizeRow[] {
  const rows: OrganizeRow[] = buildFolderRows(list, peek);
  const first = rows.findIndex((row) => (row.kind === 'conversation' || row.kind === 'more') && row.folderId === null);
  rows.splice(first < 0 ? rows.length : first, 0, { kind: 'outside', key: 'outside', depth: 1 });
  return rows;
}

/** What can be dragged at a height in the list, or null. */
export function itemAt(rows: OrganizeRow[], y: number, rowHeight: number): DragItem | null {
  const row = rows[Math.floor(y / rowHeight)];
  if (row?.kind === 'folder') return { kind: 'folder', id: row.folder.id };
  return row?.kind === 'conversation' ? { kind: 'conversations', ids: [row.conversation.id] } : null;
}

/** The place under the finger at a height in the list. Whether it is allowed is for `planDrop` to say. */
export function placeAt(rows: OrganizeRow[], y: number, rowHeight: number, item: DragItem, list: FolderList): DropPlace | null {
  if (rows.length === 0) return null;
  const at = Math.max(0, y / rowHeight);
  const index = Math.min(rows.length - 1, Math.floor(at));
  const part = at - index;
  const row = rows[index];
  const frame = (folderId: string): DropPlace => ({ target: { kind: 'into', folderId }, mark: { kind: 'frame', index: rows.findIndex((r) => r.key === folderId), depth: 1 } });
  const line = (target: DropTarget, above: number): DropPlace => ({ target, mark: { kind: 'line', index: above, depth: row.depth } });

  if (row.kind === 'folder') {
    const { folder } = row;
    if (item.kind === 'folder' && part < 0.25) return line({ kind: 'before-folder', folderId: folder.id }, index);
    // Below an open folder is its first row, which is in it.
    if (item.kind === 'folder' && part > 0.75 && !row.expanded) {
      const parent = list.folders.find((f) => f.id === folder.parentFolderId)?.id ?? null;
      const siblings = childFolders(list.folders, parent);
      const next = siblings[siblings.findIndex((f) => f.id === folder.id) + 1];
      return line(next ? { kind: 'before-folder', folderId: next.id } : { kind: 'last-folder', parentId: parent }, index + 1);
    }
    return frame(folder.id);
  }
  if (row.kind === 'outside' || row.folderId === null) {
    return { target: { kind: 'unfiled' }, mark: { kind: 'frame', index: rows.findIndex((r) => r.kind === 'outside'), depth: 1 } };
  }
  const { folderId } = row;
  // A folder dropped among the conversations of another one stands last of its subfolders, which is above them.
  if (item.kind === 'folder') return { ...frame(folderId), target: { kind: 'last-folder', parentId: folderId } };
  if (row.kind !== 'conversation') return frame(folderId);
  if (part < 0.5) return line({ kind: 'before-conversation', folderId, conversationId: row.conversation.id }, index);
  const next = rows[index + 1];
  if (next?.kind === 'conversation' && next.folderId === folderId) return line({ kind: 'before-conversation', folderId, conversationId: next.conversation.id }, index + 1);
  // Below the last row that is read there are more: that is not the end of the folder.
  if (next?.kind === 'more') return line({ kind: 'before-conversation', folderId, conversationId: row.conversation.id }, index);
  return line({ kind: 'end-of-folder', folderId }, index + 1);
}
