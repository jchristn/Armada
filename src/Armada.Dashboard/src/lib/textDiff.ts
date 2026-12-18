/**
 * A line by line comparison of two texts, for reading what a revision or a retune changes. No React and no DOM.
 */

/** One row of a comparison: a line, or a run of unchanged lines that is left out. */
export interface TextDiffRow {
  kind: 'same' | 'added' | 'removed' | 'skipped';
  text: string;
  /** How many unchanged lines a skipped row stands for. */
  count: number;
}

/** Above this many cells the middle is shown as replaced as a whole, so that a huge text cannot freeze the page. */
const MAX_CELLS = 4_000_000;

function splitLines(text: string): string[] {
  return text.length === 0 ? [] : text.replace(/\r\n/g, '\n').replace(/\n$/, '').split('\n');
}

/** The rows between the common start and the common end, by longest common subsequence. */
function middleRows(before: readonly string[], after: readonly string[]): TextDiffRow[] {
  const removed = (text: string): TextDiffRow => ({ kind: 'removed', text, count: 1 });
  const added = (text: string): TextDiffRow => ({ kind: 'added', text, count: 1 });
  // With nothing in common the new text comes first: it is what the reader has to judge.
  const replaced = () => [...after.map(added), ...before.map(removed)];
  if (before.length * after.length > MAX_CELLS) return replaced();
  const width = after.length + 1;
  const lengths = new Uint32Array((before.length + 1) * width);
  for (let i = before.length - 1; i >= 0; i--) {
    for (let j = after.length - 1; j >= 0; j--) {
      lengths[i * width + j] = before[i] === after[j] ? lengths[(i + 1) * width + j + 1] + 1 : Math.max(lengths[(i + 1) * width + j], lengths[i * width + j + 1]);
    }
  }
  if (lengths[0] === 0 && before.length > 1) return replaced();
  const rows: TextDiffRow[] = [];
  let i = 0;
  let j = 0;
  while (i < before.length && j < after.length) {
    if (before[i] === after[j]) { rows.push({ kind: 'same', text: before[i], count: 1 }); i++; j++; }
    else if (lengths[(i + 1) * width + j] >= lengths[i * width + j + 1]) rows.push(removed(before[i++]));
    else rows.push(added(after[j++]));
  }
  return [...rows, ...before.slice(i).map(removed), ...after.slice(j).map(added)];
}

/** The lines that were added and removed, with a few unchanged lines around each change. */
export function textDiff(before: string, after: string, context = 2): TextDiffRow[] {
  const a = splitLines(before);
  const b = splitLines(after);
  let start = 0;
  while (start < a.length && start < b.length && a[start] === b[start]) start++;
  let end = 0;
  while (end < a.length - start && end < b.length - start && a[a.length - 1 - end] === b[b.length - 1 - end]) end++;
  const same = (text: string): TextDiffRow => ({ kind: 'same', text, count: 1 });
  const rows = [...a.slice(0, start).map(same), ...middleRows(a.slice(start, a.length - end), b.slice(start, b.length - end)), ...a.slice(a.length - end).map(same)];

  const keep = new Set<number>();
  rows.forEach((row, index) => {
    if (row.kind === 'same') return;
    for (let near = index - context; near <= index + context; near++) keep.add(near);
  });
  const shown: TextDiffRow[] = [];
  rows.forEach((row, index) => {
    if (keep.has(index)) { shown.push(row); return; }
    const last = shown[shown.length - 1];
    if (last?.kind === 'skipped') last.count++;
    else shown.push({ kind: 'skipped', text: '', count: 1 });
  });
  return shown;
}
