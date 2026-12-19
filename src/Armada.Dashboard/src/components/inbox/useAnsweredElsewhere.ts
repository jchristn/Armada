import { useCallback, useRef, useState } from 'react';
import { getInboxItem } from 'armada-ai-client';
import type { AlreadyAnsweredDetail, InboxItem } from 'armada-ai-client/types/models';
import { answeredDetail } from '../../lib/answeredElsewhere';

/** An item that another device or person settled while it was on this screen. */
export interface ElsewhereItem {
  id: string;
  item: InboxItem;
  answer: AlreadyAnsweredDetail;
}

const idOf = (item: InboxItem) => item.id ?? item.entityId ?? null;

/** Keeps the cards that were answered elsewhere, so that none disappears under the person who reads or answers it. */
export function useAnsweredElsewhere() {
  const [elsewhere, setElsewhere] = useState<ElsewhereItem[]>([]);
  const shown = useRef<InboxItem[]>([]);
  const own = useRef(new Set<string>());

  /** The person settled or hid these here, so they leave without a word. */
  const settledHere = useCallback((items: InboxItem[]) => {
    const ids = items.map(idOf).filter((id): id is string => !!id);
    ids.forEach((id) => own.current.add(id));
    setElsewhere((before) => before.filter((entry) => !ids.includes(entry.id)));
  }, []);

  /** A new list: ask what became of the items that are no longer on it. */
  const noteList = useCallback((items: InboxItem[]) => {
    const now = new Set(items.map(idOf));
    const gone = shown.current.filter((item) => !now.has(idOf(item)));
    shown.current = items;
    // An item that waits again is asked anew.
    items.forEach((item) => { const id = idOf(item); if (id) own.current.delete(id); });
    setElsewhere((before) => before.filter((entry) => !now.has(entry.id)));
    for (const item of gone) {
      const id = idOf(item);
      if (!id || own.current.has(id)) continue;
      getInboxItem(id).then((detail) => detail?.answered ?? null, answeredDetail).then((answer) => {
        if (!answer || own.current.has(id)) return;
        setElsewhere((before) => [{ id, item, answer }, ...before.filter((entry) => entry.id !== id)]);
      });
    }
  }, []);

  const dismiss = useCallback((id: string) => setElsewhere((before) => before.filter((entry) => entry.id !== id)), []);

  return { elsewhere, noteList, settledHere, dismiss };
}
