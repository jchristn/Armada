import { useCallback, useEffect, useRef, useState, type DragEvent } from 'react';
import {
  childFolders, planDrop, type DragItem, type DropTarget, type FolderList, type FolderListRow, type FolderMove,
} from './conversationFolders';

const OPEN_AFTER_MS = 600;
const SCROLL_EDGE_PX = 36;
const SCROLL_STEP_PX = 10;

/** Where the row that is dragged would land, for drawing it. */
export interface DropMark {
  key: string;
  /** A line above or below the row, an outline around it, the area outside folders, or not accepted here. */
  at: 'before' | 'after' | 'into' | 'unfiled' | 'refused';
}

interface Options {
  enabled: boolean;
  list: FolderList;
  rows: FolderListRow[];
  onDrop: (move: FolderMove) => void;
  /** Open a closed folder for the drag; null closes them again. */
  onOpen: (folderId: string | null) => void;
}

interface Landing {
  target: DropTarget;
  mark: DropMark;
}

/** What is under the pointer. `ratio` is how far down the row it is, from 0 to 1. */
export function landingOn(list: FolderList, rows: FolderListRow[], item: DragItem, row: FolderListRow | null, ratio: number): Landing {
  if (!row || (row.kind !== 'folder' && !row.folderId)) return { target: { kind: 'unfiled' }, mark: { key: '', at: 'unfiled' } };
  if (row.kind === 'folder') {
    const { folder } = row;
    if (item.kind === 'folder' && ratio < 0.25) return { target: { kind: 'before-folder', folderId: folder.id }, mark: { key: row.key, at: 'before' } };
    const siblings = childFolders(list.folders, folder.parentFolderId ?? null);
    if (item.kind === 'folder' && ratio > 0.75 && !row.expanded && siblings[siblings.length - 1]?.id === folder.id) {
      return { target: { kind: 'last-folder', parentId: folder.parentFolderId ?? null }, mark: { key: row.key, at: 'after' } };
    }
    return { target: { kind: 'into', folderId: folder.id }, mark: { key: row.key, at: 'into' } };
  }
  const folderId = row.folderId as string;
  if (item.kind === 'folder') return { target: { kind: 'last-folder', parentId: folderId }, mark: { key: folderId, at: 'into' } };
  if (row.kind !== 'conversation') return { target: { kind: 'into', folderId }, mark: { key: folderId, at: 'into' } };
  if (ratio < 0.5) return { target: { kind: 'before-conversation', folderId, conversationId: row.conversation.id }, mark: { key: row.key, at: 'before' } };
  const next = rows[rows.indexOf(row) + 1];
  if (next?.kind === 'conversation' && next.folderId === folderId) {
    return { target: { kind: 'before-conversation', folderId, conversationId: next.conversation.id }, mark: { key: row.key, at: 'after' } };
  }
  // More of the folder follows, so below this row is not its end.
  if (next?.kind === 'more') return { target: { kind: 'before-conversation', folderId, conversationId: row.conversation.id }, mark: { key: row.key, at: 'before' } };
  return { target: { kind: 'end-of-folder', folderId }, mark: { key: row.key, at: 'after' } };
}

/** Dragging rows of the conversation list with the browser's own drag events. */
export function useFolderDrag({ enabled, list, rows, onDrop, onOpen }: Options) {
  const [item, setItem] = useState<DragItem | null>(null);
  const [mark, setMark] = useState<DropMark | null>(null);
  const itemRef = useRef<DragItem | null>(null);
  const hoverRef = useRef<{ id: string; timer: number } | null>(null);
  const scrollRef = useRef<{ by: number; timer: number } | null>(null);
  const listRef = useRef<HTMLUListElement>(null);

  const stopHover = useCallback(() => {
    if (hoverRef.current) window.clearTimeout(hoverRef.current.timer);
    hoverRef.current = null;
  }, []);

  const scroll = useCallback((by: number) => {
    if (scrollRef.current?.by === by) return;
    if (scrollRef.current) window.clearInterval(scrollRef.current.timer);
    scrollRef.current = by === 0 ? null : { by, timer: window.setInterval(() => { if (listRef.current) listRef.current.scrollTop += by; }, 16) };
  }, []);

  const end = useCallback(() => {
    stopHover();
    scroll(0);
    itemRef.current = null;
    setItem(null);
    setMark(null);
    onOpen(null);
  }, [onOpen, scroll, stopHover]);
  const endRef = useRef(end);
  endRef.current = end;
  useEffect(() => () => { stopHover(); scroll(0); }, [scroll, stopHover]);
  // The row that is dragged can leave the page while it is dragged (a live change), and then it never reports the end.
  useEffect(() => {
    if (!item) return undefined;
    const finish = () => endRef.current();
    document.addEventListener('dragend', finish);
    document.addEventListener('drop', finish);
    return () => { document.removeEventListener('dragend', finish); document.removeEventListener('drop', finish); };
  }, [item]);

  const landing = (event: DragEvent, dragged: DragItem): Landing => {
    const element = (event.target as Element).closest?.('[data-row-key]') ?? null;
    const row = element ? rows.find((r) => r.key === element.getAttribute('data-row-key')) ?? null : null;
    const box = element?.getBoundingClientRect();
    return landingOn(list, rows, dragged, row, box && box.height > 0 ? (event.clientY - box.top) / box.height : 0);
  };

  const rowProps = (dragged: DragItem, label: string) => (enabled ? {
    draggable: true,
    onDragStart: (event: DragEvent) => {
      event.stopPropagation();
      event.dataTransfer.effectAllowed = 'move';
      // Firefox starts no drag without data.
      event.dataTransfer.setData('text/plain', label);
      itemRef.current = dragged;
      setItem(dragged);
    },
  } : {});

  const listProps = enabled ? {
    onDragOver: (event: DragEvent<HTMLUListElement>) => {
      const dragged = itemRef.current;
      if (!dragged) return;
      const at = landing(event, dragged);
      const plan = planDrop(list, dragged, at.target);
      const shown: DropMark = plan.move ? at.mark : { key: at.mark.key, at: 'refused' };
      setMark((current) => (current?.key === shown.key && current.at === shown.at ? current : shown));
      if (plan.move) {
        event.preventDefault();
        event.dataTransfer.dropEffect = 'move';
      }
      const over = at.mark.at === 'into' ? list.folders.find((f) => f.id === at.mark.key && f.collapsed) : undefined;
      if (hoverRef.current?.id !== over?.id) {
        stopHover();
        if (over && plan.refused !== 'own-branch') hoverRef.current = { id: over.id, timer: window.setTimeout(() => onOpen(over.id), OPEN_AFTER_MS) };
      }
      const box = event.currentTarget.getBoundingClientRect();
      scroll(event.clientY < box.top + SCROLL_EDGE_PX ? -SCROLL_STEP_PX : event.clientY > box.bottom - SCROLL_EDGE_PX ? SCROLL_STEP_PX : 0);
    },
    onDragLeave: (event: DragEvent<HTMLUListElement>) => {
      if (event.currentTarget.contains(event.relatedTarget as Node | null)) return;
      stopHover();
      scroll(0);
      setMark(null);
    },
    onDrop: (event: DragEvent<HTMLUListElement>) => {
      const dragged = itemRef.current;
      if (!dragged) return;
      event.preventDefault();
      const plan = planDrop(list, dragged, landing(event, dragged).target);
      end();
      if (plan.move) onDrop(plan.move);
    },
  } : {};

  return { listRef, item, mark, rowProps, listProps };
}
