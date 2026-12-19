import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { configureClient, enumerateConsults, enumerateMessages, enumerateMessageThreads, getConsult, getMessageThread, sendMessage, setAuthToken } from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function called(fetchMock: ReturnType<typeof stub>) {
  const [url, init] = onlyCallArgs(fetchMock);
  const body = init.body ? (JSON.parse(String(init.body)) as Record<string, unknown>) : {};
  return { path: new URL(url, 'http://localhost').pathname, method: init.method, sent: Object.fromEntries(Object.entries(body).map(([key, value]) => [key.toLowerCase(), value])) };
}

describe('consults and messages', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  it('pages consults with the filters in the body and reads them in camel case', async () => {
    const fetchMock = stub(200, { Objects: [{ Id: 'cns_1', State: 'Answered', AskerEmployeeId: 'emp_1', EmployeeId: 'emp_2', AnswerText: 'Yes.', References: ['src/a.cs'] }], TotalRecords: 1 });
    const page = await enumerateConsults({ status: 'Answered', employeeId: 'emp_2' });
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/consults/enumerate', method: 'POST', sent: { status: 'Answered', employeeid: 'emp_2' } });
    expect(page.objects[0]).toMatchObject({ id: 'cns_1', state: 'Answered', askerEmployeeId: 'emp_1', answerText: 'Yes.', references: ['src/a.cs'] });
  });

  it('reads one consult by id', async () => {
    const fetchMock = stub(200, { Id: 'cns_1', State: 'Running' });
    expect((await getConsult('cns_1')).state).toBe('Running');
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/consults/cns_1', method: 'GET' });
  });

  it('sends a message and reads its recipients', async () => {
    const fetchMock = stub(201, { Id: 'emg_1', MessageThreadId: 'mth_1', Recipients: [{ EmployeeId: 'emp_2', Name: 'Director', DeliveredUtc: null }] });
    const sent = await sendMessage({ to: ['Director'], body: 'Hold the release.', urgency: 'Urgent' });
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/messages', method: 'POST', sent: { to: ['Director'], body: 'Hold the release.', urgency: 'Urgent' } });
    expect(sent).toMatchObject({ id: 'emg_1', messageThreadId: 'mth_1', recipients: [{ employeeId: 'emp_2', name: 'Director', deliveredUtc: null }] });
  });

  it('pages messages and threads, and reads a thread', async () => {
    let fetchMock = stub(200, { Objects: [], TotalRecords: 0 });
    await enumerateMessages({ messageThreadId: 'mth_1' });
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/messages/enumerate', sent: { messagethreadid: 'mth_1' } });
    fetchMock = stub(200, { Objects: [], TotalRecords: 0 });
    await enumerateMessageThreads({ status: 'Open' });
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/message-threads/enumerate', sent: { status: 'Open' } });
    fetchMock = stub(200, { Thread: { Id: 'mth_1', State: 'Closed' }, Messages: [{ Id: 'emg_1', BodyText: 'Hello' }] });
    const detail = await getMessageThread('mth_1');
    expect(called(fetchMock)).toMatchObject({ path: '/api/v1/message-threads/mth_1', method: 'GET' });
    expect(detail).toMatchObject({ thread: { state: 'Closed' }, messages: [{ bodyText: 'Hello' }] });
  });
});
