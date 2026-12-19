import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { A2AStreamUpdate } from '../types/models.ts';
import { a2aStreamUpdate, splitServerEvents } from './a2aStream.ts';
import { configureClient, setAuthToken, streamA2AMessage } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

const status = (state: string, text?: string) => JSON.stringify({ statusUpdate: { taskId: 't1', contextId: 'c1', status: { state, ...(text ? { message: { parts: [{ text }] } } : {}) } } });

function answer(chunks: string[], code = 200) {
  const body = new ReadableStream<Uint8Array>({
    start(controller) {
      for (const chunk of chunks) controller.enqueue(new TextEncoder().encode(chunk));
      controller.close();
    },
  });
  const fetchMock = vi.fn().mockImplementation(async () => new Response(body, { status: code }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('A2A message stream', () => {
  beforeEach(() => { configureClient({ checkContract: false }); setAuthToken('tok'); });
  afterEach(() => { vi.unstubAllGlobals(); configureClient({ checkContract: true }); setAuthToken(null); });

  it('sends the message to the employee and reports each state and the result', async () => {
    const artifact = JSON.stringify({ artifactUpdate: { taskId: 't1', contextId: 'c1', artifact: { parts: [{ text: 'It is safe.' }] } } });
    const whole = `: connected\n\ndata: ${status('TASK_STATE_WORKING')}\n\ndata: ${artifact}\n\ndata: ${status('TASK_STATE_COMPLETED', 'It is safe.')}\n\n`;
    const fetchMock = answer([whole.slice(0, 40), whole.slice(40, 130), whole.slice(130)]);
    const updates: A2AStreamUpdate[] = [];
    await streamA2AMessage('default', 'qalead', { text: 'Is it safe?', vesselId: 'vsl_1' }, (update) => updates.push(update));
    const [url, init] = onlyCallArgs(fetchMock);
    expect(new URL(url, 'http://localhost').pathname).toBe('/a2a/default/qalead/message:stream');
    expect(init.headers).toMatchObject({ 'X-Token': 'tok', 'A2A-Version': '1.0' });
    const sent = JSON.parse(String(init.body)) as { message: Record<string, unknown> };
    expect(sent.message).toMatchObject({ role: 'ROLE_USER', parts: [{ text: 'Is it safe?' }], metadata: { vesselId: 'vsl_1' } });
    expect(sent.message).not.toHaveProperty('taskId');
    expect(updates.map((update) => [update.state, update.artifact, update.text])).toEqual([['Working', false, null], [null, true, 'It is safe.'], ['Completed', false, 'It is safe.']]);
  });

  it('answers a task that waits for input by its id', async () => {
    const fetchMock = answer([]);
    await streamA2AMessage('default', 'qalead', { text: 'approve', taskId: 't1', contextId: 'c1' }, () => undefined);
    const sent = JSON.parse(String(onlyCallArgs(fetchMock)[1].body)) as { message: Record<string, unknown> };
    expect(sent.message).toMatchObject({ taskId: 't1', contextId: 'c1' });
  });

  it('gives the message and the code of a refusal', async () => {
    answer([JSON.stringify({ error: { code: 429, message: 'Too many tasks.', details: [{ '@type': 'type.googleapis.com/google.rpc.ErrorInfo', reason: 'UNSUPPORTED_OPERATION', metadata: { armadaCode: 'SlowDown' } }] } })], 429);
    await expect(streamA2AMessage('default', 'qalead', { text: 'Hi' }, () => undefined)).rejects.toMatchObject({ message: 'Too many tasks.', status: 429, data: { code: 'SlowDown' } });
  });

  it('reads a whole task with its refusal code, and skips what says nothing', () => {
    expect(a2aStreamUpdate(JSON.stringify({ task: { id: 't2', status: { state: 'TASK_STATE_REJECTED', message: { metadata: { armadaCode: 'Frozen' } } } } }))).toMatchObject({ taskId: 't2', state: 'Rejected', code: 'Frozen' });
    expect(a2aStreamUpdate('{}')).toBeNull();
    expect(splitServerEvents('data: 1\r\n\r\ndata: 2')).toEqual({ data: ['1'], rest: 'data: 2' });
  });
});
