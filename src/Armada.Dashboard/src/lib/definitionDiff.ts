/**
 * A change to an employee's definition as the lines that differ, for the surfaces that show it as plain lines (the
 * mobile app and VS Code). The dashboard draws its own comparison from lib/textDiff. No React and no DOM.
 */
import type { DefinitionChange } from 'armada-ai-client/types/models';
import { RETUNE_FIELD_TEXT } from './organization';

/** One line of a change: taken out, put in, or unchanged text around it. */
export interface ChangedLine {
  kind: 'removed' | 'added' | 'same';
  text: string;
}

/** The field of a change in words (English, translate with t()); a field without words keeps the server's name. */
export function fieldText(field: string): string {
  return RETUNE_FIELD_TEXT[field] ?? field;
}

function linesOf(text: string | null | undefined): string[] {
  return text ? text.replace(/\r\n/g, '\n').split('\n') : [];
}

/**
 * The lines that differ between two texts, the removed ones first, with one unchanged line before and after them. Only
 * the part between the first and the last difference is shown, so a small change in long instructions stays short.
 */
export function changedLines(before: string | null | undefined, after: string | null | undefined): ChangedLine[] {
  const old = linesOf(before);
  const next = linesOf(after);
  let start = 0;
  while (start < old.length && start < next.length && old[start] === next[start]) start += 1;
  if (start === old.length && start === next.length) return [];
  let end = 0;
  while (end < old.length - start && end < next.length - start && old[old.length - 1 - end] === next[next.length - 1 - end]) end += 1;
  const line = (kind: ChangedLine['kind']) => (text: string): ChangedLine => ({ kind, text });
  return [
    ...old.slice(Math.max(0, start - 1), start).map(line('same')),
    ...old.slice(start, old.length - end).map(line('removed')),
    ...next.slice(start, next.length - end).map(line('added')),
    ...old.slice(old.length - end, old.length - end + 1).map(line('same')),
  ];
}

/** The server stores this field in milliseconds, and its words say seconds. */
function shown(field: string, value: string | null | undefined): string | null | undefined {
  return field === 'FirstResponseTimeoutMs' && value ? String(Math.round(Number(value) / 1000)) : value;
}

/** The lines that differ in one changed field, in the unit its words name. */
export function fieldLines(change: Pick<DefinitionChange, 'field' | 'before' | 'after'>): ChangedLine[] {
  return changedLines(shown(change.field, change.before), shown(change.field, change.after));
}
