import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, answerEscalation, decideDispute, dismissInboxNotices, enumerateDisputes, enumerateEscalations, getDispute, getEscalation, passUpEscalation, setAuthToken } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('escalations and disputes', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  function sentBy(fetchMock: ReturnType<typeof stub>) {
    const [url, init] = onlyCallArgs(fetchMock);
    const body = init.body ? (JSON.parse(String(init.body)) as Record<string, unknown>) : {};
    return {
      call: `${init.method} ${new URL(url, 'http://localhost').pathname}`,
      body: Object.fromEntries(Object.entries(body).map(([key, value]) => [key.toLowerCase(), value])),
    };
  }

  it('pages escalations with the filters in the body and reads them in camel case', async () => {
    const fetchMock = stub(200, { Objects: [{ Id: 'esc_1', State: 'Open', Level: 'Person', Question: 'Which port?', Options: [{ Label: '8080' }], Recommendation: 1 }], TotalRecords: 1 });
    const page = await enumerateEscalations({ status: 'Open', level: 'Person', maxResults: 5 });
    const sent = sentBy(fetchMock);
    expect(sent.call).toBe('POST /api/v1/escalations/enumerate');
    expect(sent.body).toMatchObject({ status: 'Open', level: 'Person', maxresults: 5 });
    expect(page.objects[0]).toMatchObject({ id: 'esc_1', level: 'Person', options: [{ label: '8080' }], recommendation: 1 });
  });

  it('reads both positions of a dispute', async () => {
    const fetchMock = stub(200, { Id: 'fnd_1', State: 'Open', Author: { EmployeeId: 'emp_1', Text: 'No test' }, Addressee: { EmployeeId: 'emp_2', Text: 'Covered' } });
    const dispute = await getDispute('fnd_1');
    expect(sentBy(fetchMock).call).toBe('GET /api/v1/disputes/fnd_1');
    expect(dispute).toMatchObject({ author: { text: 'No test' }, addressee: { employeeId: 'emp_2' } });
  });

  it.each([
    ['GET /api/v1/escalations/esc_1', () => getEscalation('esc_1'), {}],
    ['POST /api/v1/escalations/esc_1/answer', () => answerEscalation('esc_1', { option: 2, answer: 'Tell them' }), { option: 2, answer: 'Tell them' }],
    ['POST /api/v1/escalations/esc_1/pass-up', () => passUpEscalation('esc_1', { reason: 'Not mine' }), { reason: 'Not mine' }],
    ['POST /api/v1/disputes/enumerate', () => enumerateDisputes({ status: 'Decided' }), { status: 'Decided' }],
    ['POST /api/v1/disputes/fnd_1/decide', () => decideDispute('fnd_1', { decision: 'Uphold', reason: 'Right' }), { decision: 'Uphold', reason: 'Right' }],
    ['POST /api/v1/inbox/dismiss', () => dismissInboxNotices({ ids: ['mal_1'] }), { ids: ['mal_1'] }],
  ])('sends %s', async (call, send, body) => {
    const fetchMock = stub(200, {});
    await send();
    const sent = sentBy(fetchMock);
    expect(sent.call).toBe(call);
    expect(sent.body).toMatchObject(body);
  });
});
