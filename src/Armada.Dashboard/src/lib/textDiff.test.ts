import { describe, expect, it } from 'vitest';
import { textDiff } from './textDiff';

const short = (rows: ReturnType<typeof textDiff>) => rows.map((row) => (row.kind === 'skipped' ? `...${row.count}` : `${{ same: ' ', added: '+', removed: '-' }[row.kind]}${row.text}`));

describe('textDiff', () => {
  it('shows the changed lines with a little of what is around them', () => {
    const before = ['1', '2', '3', '4', '5', '6', '7', '8'].join('\n');
    expect(short(textDiff(before, before.replace('5', 'five')))).toEqual(['...2', ' 3', ' 4', '-5', '+five', ' 6', ' 7', '...1']);
  });

  it('finds added and removed lines, also at the ends and in an empty text', () => {
    expect(short(textDiff('a\nb', 'a\nb\nc'))).toEqual([' a', ' b', '+c']);
    expect(short(textDiff('a\nb\nc', 'b\nc\nd'))).toEqual(['-a', ' b', ' c', '+d']);
    expect(short(textDiff('', 'a'))).toEqual(['+a']);
    expect(short(textDiff('a\r\nb\r\n', 'a\nb'))).toEqual(['...2']);
  });

  it('a text too large to compare line by line is shown as replaced', () => {
    const lines = (mark: string) => Array.from({ length: 2100 }, (_, i) => `${mark}${i}`).join('\n');
    const rows = textDiff(lines('a'), lines('b'));
    expect(rows).toHaveLength(4200);
    expect(rows[0].kind).toBe('added');
  });

  it('a text that shares nothing with the one before shows the new one first', () => {
    expect(short(textDiff('a\nb', 'c'))).toEqual(['+c', '-a', '-b']);
    expect(short(textDiff('a', 'b'))).toEqual(['-a', '+b']);
  });
});
