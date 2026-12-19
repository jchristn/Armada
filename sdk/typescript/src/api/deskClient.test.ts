import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  createNotificationEndpoint,
  deleteNotificationEndpoint,
  enumerateEmployeeInbox,
  enumerateNotificationDeliveries,
  enumerateNotificationEndpoints,
  enumerateReports,
  getDeliveryPreferences,
  getEmployeeDesk,
  getNotificationEndpoint,
  getReport,
  listNotificationEvents,
  setDeliveryPreferences,
  testNotificationEndpoint,
  updateNotificationEndpoint,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('inboxes, desks, reports, notification endpoints and delivery preferences', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['enumerates an employee inbox', () => enumerateEmployeeInbox('emp_1', { state: 'Pending' }), 'POST', '/api/v1/employees/emp_1/inbox/enumerate'],
    ['reads a desk', () => getEmployeeDesk('emp_1'), 'GET', '/api/v1/employees/emp_1/desk'],
    ['enumerates reports', () => enumerateReports({ kind: 'Brief' }), 'POST', '/api/v1/reports/enumerate'],
    ['reads a report', () => getReport('rpt_1'), 'GET', '/api/v1/reports/rpt_1'],
    ['lists notification events', () => listNotificationEvents(), 'GET', '/api/v1/notification-endpoints/events'],
    ['enumerates endpoints', () => enumerateNotificationEndpoints({ maxResults: 5 }), 'POST', '/api/v1/notification-endpoints/enumerate'],
    ['reads an endpoint', () => getNotificationEndpoint('nep_1'), 'GET', '/api/v1/notification-endpoints/nep_1'],
    ['creates an endpoint', () => createNotificationEndpoint({ name: 'pager', url: 'https://hooks.example.com/a', events: ['*'] }), 'POST', '/api/v1/notification-endpoints'],
    ['changes an endpoint', () => updateNotificationEndpoint('nep_1', { rotateSecret: true }), 'PUT', '/api/v1/notification-endpoints/nep_1'],
    ['deletes an endpoint', () => deleteNotificationEndpoint('nep_1'), 'DELETE', '/api/v1/notification-endpoints/nep_1'],
    ['tests an endpoint', () => testNotificationEndpoint('nep_1'), 'POST', '/api/v1/notification-endpoints/nep_1/test'],
    ['enumerates deliveries', () => enumerateNotificationDeliveries('nep_1', { status: 'Failed' }), 'POST', '/api/v1/notification-endpoints/nep_1/deliveries/enumerate'],
    ['reads delivery preferences', () => getDeliveryPreferences(), 'GET', '/api/v1/inbox/preferences'],
    ['sets delivery preferences', () => setDeliveryPreferences({ tiers: [{ tier: 'Notice', mode: 'PushNow' }], kinds: [], quietHours: null }), 'PUT', '/api/v1/inbox/preferences'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect(init.method).toBe(method);
  });

  it('sends the filters and the endpoint fields as given', async () => {
    let fetchMock = stub(200, {});
    await enumerateEmployeeInbox('Chief', { kind: 'Escalation', urgency: 'Urgent' });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ kind: 'Escalation', urgency: 'Urgent' });
    vi.unstubAllGlobals();
    fetchMock = stub(200, {});
    await enumerateReports({ kind: 'Brief', maxResults: 25, skip: 50 });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ kind: 'Brief', maxResults: 25, skip: 50 });
    vi.unstubAllGlobals();
    fetchMock = stub(201, {});
    await createNotificationEndpoint({ name: 'pager', url: 'https://hooks.example.com/a', events: ['freeze.placed'], credentialSecret: 'pager-token' });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ name: 'pager', url: 'https://hooks.example.com/a', events: ['freeze.placed'], credentialSecret: 'pager-token' });
  });
});
