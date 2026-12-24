import { elsewhereText } from '../approvals/decisions';

const t = (text: string, params?: Record<string, unknown>) => text.replace(/\{\{(\w+)\}\}/g, (_all, key: string) => String(params?.[key] ?? ''));

describe('who answered an item first', () => {
  it('says Armada released it when no person is recorded, not only that it no longer waits', () => {
    expect(elsewhereText(t, { waiting: false, status: 'Released', byKind: 'Server' }, 'usr_me', new Map())).toBe('Armada answered this, with no person recorded: Released');
  });

  it('still names a person, and says only that it no longer waits when nothing is known', () => {
    expect(elsewhereText(t, { waiting: false, status: 'Released', byUserId: 'usr_2', byKind: 'Person' }, 'usr_me', new Map([['usr_2', 'Ada']]))).toBe('Ada answered this: Released');
    expect(elsewhereText(t, { waiting: false }, 'usr_me', new Map())).toBe('This no longer waits for an answer.');
  });
});
