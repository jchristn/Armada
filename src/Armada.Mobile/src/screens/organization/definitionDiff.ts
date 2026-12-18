import type { DefinitionChange } from 'armada-ai-client/types/models';

/** What a field of an employee's definition is called (English, translate with t()). */
const FIELD_TEXT: Record<string, string> = {
  PromptTemplateContent: 'Instructions',
  PromptTemplateName: 'Prompt Template',
  DefaultCaptainId: 'Default Captain',
  CaptainPriorities: 'Captain priorities',
  Ladder: 'Tier-up ladder',
  SelectionStrategy: 'Selection strategy',
  PriorityAvailability: 'When a priority is unavailable',
  PriorityExhaustion: 'When all priorities are unavailable',
  StageBudgetMinutes: 'Stage budget (minutes)',
  OverrunAction: 'On overrun',
};

/** Pure: the field of a change in words; a field without words keeps its name. */
export function fieldText(change: Pick<DefinitionChange, 'field'>): string {
  return FIELD_TEXT[change.field] ?? change.field;
}

/** One line of a change: taken out, put in, or unchanged text around it. */
export interface ChangedLine {
  kind: 'removed' | 'added' | 'same';
  text: string;
}

function linesOf(text: string | null | undefined): string[] {
  return text ? text.replace(/\r\n/g, '\n').split('\n') : [];
}

/**
 * Pure: the lines that differ between two texts, the removed ones first, with one unchanged line before and after them.
 * Only the part between the first and the last difference is shown, so a small change in long instructions stays short.
 */
export function changedLines(before: string | null | undefined, after: string | null | undefined): ChangedLine[] {
  const old = linesOf(before);
  const next = linesOf(after);
  let start = 0;
  while (start < old.length && start < next.length && old[start] === next[start]) start += 1;
  let end = 0;
  while (end < old.length - start && end < next.length - start && old[old.length - 1 - end] === next[next.length - 1 - end]) end += 1;
  if (start === old.length && start === next.length) return [];
  const line = (kind: ChangedLine['kind']) => (text: string): ChangedLine => ({ kind, text });
  return [
    ...old.slice(Math.max(0, start - 1), start).map(line('same')),
    ...old.slice(start, old.length - end).map(line('removed')),
    ...next.slice(start, next.length - end).map(line('added')),
    ...old.slice(old.length - end, old.length - end + 1).map(line('same')),
  ];
}
