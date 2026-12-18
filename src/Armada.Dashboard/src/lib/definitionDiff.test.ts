import { describe, expect, it } from 'vitest';
import { changedLines, fieldLines, fieldText } from './definitionDiff';

describe('definitionDiff', () => {
  it('shows the lines that differ with one unchanged line around them', () => {
    const lines = Array.from({ length: 60 }, (_, i) => `Line ${i}`);
    const after = [...lines];
    after[50] = 'Reject work without tests.';
    expect(changedLines(lines.join('\n'), after.join('\r\n')).map((line) => `${line.kind} ${line.text}`)).toEqual(['same Line 49', 'removed Line 50', 'added Reject work without tests.', 'same Line 51']);
    expect(changedLines('a', 'a')).toEqual([]);
    expect(changedLines(null, 'a')).toEqual([{ kind: 'added', text: 'a' }]);
    expect(changedLines('a', undefined)).toEqual([{ kind: 'removed', text: 'a' }]);
  });

  it('names a field in words and keeps the name of one it does not know', () => {
    expect(fieldText('PromptTemplateContent')).toBe('Instructions');
    expect(fieldText('SomethingNew')).toBe('SomethingNew');
  });

  it('shows the first-response timeout in the seconds its name says', () => {
    expect(fieldText('FirstResponseTimeoutMs')).toContain('seconds');
    expect(fieldLines({ field: 'FirstResponseTimeoutMs', before: null, after: '90000' })).toEqual([{ kind: 'added', text: '90' }]);
    expect(fieldLines({ field: 'StageBudgetMinutes', before: '30', after: '45' }).map((line) => line.text)).toEqual(['30', '45']);
  });
});
