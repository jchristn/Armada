import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  createEmployeeNote,
  deleteEmployeeNote,
  getEmployeeNote,
  listEmployeeMemory,
  setAuthToken,
  updateEmployeeNote,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('employee memory: notes, pins and what an employee reads', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['lists the notes of an employee', () => listEmployeeMemory('emp_1'), 'GET', '/api/v1/employees/emp_1/memory'],
    ['lists what an employee reads, pinned only', () => listEmployeeMemory('emp_1', { reads: true, pinned: true, maxResults: 5 }), 'GET', '/api/v1/employees/emp_1/memory?maxResults=5&reads=true&pinned=true'],
    ['filters by scope and key', () => listEmployeeMemory('emp_1', { memoryScope: 'Team', key: 'lesson/a' }), 'GET', '/api/v1/employees/emp_1/memory?memoryScope=Team&key=lesson/a'],
    ['writes a note', () => createEmployeeNote('emp_1', { content: 'c' }), 'POST', '/api/v1/employees/emp_1/memory'],
    ['reads a note', () => getEmployeeNote('emp_1', 'mem_1'), 'GET', '/api/v1/employees/emp_1/memory/mem_1'],
    ['changes a note', () => updateEmployeeNote('emp_1', 'mem_1', { pinned: true, expectedVersion: 2 }), 'PUT', '/api/v1/employees/emp_1/memory/mem_1'],
    ['deletes a note', () => deleteEmployeeNote('emp_1', 'mem_1'), 'DELETE', '/api/v1/employees/emp_1/memory/mem_1'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect(init.method).toBe(method);
  });

  it('sends the expected version and the pin with a change, and reads the scope back', async () => {
    const fetchMock = stub(200, { Id: 'mem_1', MemoryScope: 'Team', EmployeeId: 'emp_1', Pinned: true, Version: 3 });
    const note = await updateEmployeeNote('emp_1', 'mem_1', { pinned: true, expectedVersion: 2 });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ pinned: true, expectedVersion: 2 });
    expect(note.memoryScope).toBe('Team');
    expect(note.pinned).toBe(true);
  });

  it('surfaces a version conflict as an error', async () => {
    stub(409, { Error: 'Conflict', Message: 'The note changed after you read it.', Data: { Code: 'MemoryVersionConflict', CurrentVersion: 4 } });
    await expect(updateEmployeeNote('emp_1', 'mem_1', { content: 'x', expectedVersion: 2 })).rejects.toThrow();
  });
});
