import { parsePushData, pushText } from '../push/payload';

const translate = (text: string) => (text === 'Mission "{{mission}}" failed.' ? 'Die Mission "{{mission}}" ist fehlgeschlagen.' : text);

describe('push wording', () => {
  it('words a push from its key and values in the app language', () => {
    const payload = parsePushData({ kind: 'failed', url: '/missions/msn_1', entityId: 'msn_1', messageKey: 'Mission "{{mission}}" failed.', messageParams: { mission: 'Fix' } });
    expect(pushText(translate, payload!)).toBe('Die Mission "Fix" ist fehlgeschlagen.');
  });

  it('ignores a push without a key or with a malformed one', () => {
    expect(pushText(translate, parsePushData({ kind: 'failed', url: '/missions/msn_1' })!)).toBeNull();
    expect(pushText(translate, parsePushData({ kind: 'failed', messageKey: { a: 1 }, messageParams: 'x' })!)).toBeNull();
    expect(pushText(translate, parsePushData({ kind: 'failed', messageKey: 'x {{a}}', messageParams: { a: 7 } })!)).toBe('x {{a}}');
  });
});
