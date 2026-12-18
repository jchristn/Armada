import type { ConversationMessage } from 'armada-ai-client/types/models';
import { describe, expect, it } from 'vitest';
import { readFirstReply, setupCaptains } from './firstAnswer';

const message = (sequence: number, role: string, kind: string, contentText: string) => ({ id: `m${sequence}`, conversationId: 'c', sequence, role, kind, contentText }) as ConversationMessage;
const read = (...messages: ConversationMessage[]) => readFirstReply({ messages, hasMore: false }, 'm2');

describe('firstAnswer', () => {
  it('reads only what follows the question, and no cards', () => {
    expect(read(message(1, 'Assistant', 'Text', 'old'), message(2, 'User', 'Text', 'q'))).toBeNull();
    expect(read(message(2, 'User', 'Text', 'q'), message(3, 'Assistant', 'CliPermission', 'may I'))).toBeNull();
    expect(read(message(4, 'Assistant', 'Text', 'yes'), message(2, 'User', 'Text', 'q'))).toEqual({ state: 'answered', text: 'yes' });
    expect(read(message(2, 'User', 'Text', 'q'), message(3, 'Assistant', 'Error', 'not signed in'))).toEqual({ state: 'failed', text: 'not signed in' });
    expect(readFirstReply({ messages: [message(3, 'Assistant', 'Text', 'other')], hasMore: false }, 'm2')).toBeNull();
  });

  it('offers idle captains, those that can answer first', () => {
    const captain = (id: string, runtime: string, state: string, active = true) => ({ id, name: id, runtime, state, active }) as never;
    expect(setupCaptains([captain('a', 'Custom', 'Idle'), captain('b', 'Codex', 'Idle'), captain('c', 'Codex', 'Working'), captain('d', 'Codex', 'Idle', false)]).map((c) => c.id)).toEqual(['b', 'a']);
  });
});
