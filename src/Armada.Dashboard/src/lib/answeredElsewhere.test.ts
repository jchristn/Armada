import { describe, expect, it } from 'vitest';
import { answeredElsewhereText } from './answeredElsewhere';

describe('answeredElsewhereText', () => {
  const t = (text: string, params?: Record<string, unknown>) => text.replace(/\{\{(\w+)\}\}/g, (_all, key: string) => String(params?.[key] ?? ''));

  it('says Armada released it when no person is recorded, not only that it no longer waits', () => {
    expect(answeredElsewhereText(t, { code: 'AlreadyAnswered', answer: 'Released', answeredByKind: 'Server', answeredUtc: '2026-12-23T22:26:29Z' }, 'usr_me'))
      .toBe('Armada answered this, with no person recorded: Released');
  });

  it('names the person who released it', () => {
    expect(answeredElsewhereText(t, { code: 'AlreadyAnswered', answer: 'Released', answeredByKind: 'Person', answeredByUserId: 'usr_2', answeredByName: 'Ada', answeredUtc: '2026-12-23T22:26:29Z' }, 'usr_me'))
      .toBe('Ada answered this: Released');
  });
});
