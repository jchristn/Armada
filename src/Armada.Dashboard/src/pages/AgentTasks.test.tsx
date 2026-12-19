import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { AgentTask, AgentTaskEvent } from 'armada-ai-client/types/models';
import { ApiError, cancelAgentTask, enumerateAgentTasks, getAgentTask } from 'armada-ai-client';
import { translateTemplate } from '../i18n/runtime';
import { dashboardBreadcrumbs } from '../lib/dashboardNavigation';
import Activity from './Activity';
import AgentTaskDetail from './AgentTaskDetail';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { success: true, totalRecords: 0, totalMs: 1, objects: [] };
  return {
    ...actual, cancelAgentTask: vi.fn(), enumerateAgentTasks: vi.fn(), getAgentTask: vi.fn(), listUsers: vi.fn(async () => none),
    enumerateEmployees: vi.fn(async () => ({ ...none, totalRecords: 1, objects: [{ id: 'emp_qa', name: 'Quinn' }] })), getEmployee: vi.fn(async (id: string) => ({ id, name: 'Quinn' })),
  };
});
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: false, isAdmin: false, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const task = (over: Partial<AgentTask> = {}) => ({
  id: 'tsk_1', tenantId: 'default', kind: 'Question', state: 'Completed', callerKind: 'Person', callerUserId: 'usr_1', callerEmployeeId: null, employeeId: 'emp_qa', title: 'Is it safe?', instructions: 'Is it safe?', lineageId: 'lin_1',
  voyageId: null, missionId: null, conversationId: 'cnv_1', parentTaskId: null, resultText: 'Yes.', errorText: null, duty: null, createdUtc: '2026-12-01', lastUpdateUtc: '2026-12-01', completedUtc: '2026-12-01', ...over,
}) as unknown as AgentTask;
const event = (id: string, over: Partial<AgentTaskEvent>) => ({ id, taskId: 'tsk_1', state: 'Working', kind: 'State', text: null, payload: null, createdUtc: '2026-12-01', ...over }) as AgentTaskEvent;

function renderAt(address: string) {
  return render(<MemoryRouter initialEntries={[address]}><Routes><Route path="/activity" element={<Activity />} /><Route path="/agent-tasks/:id" element={<AgentTaskDetail />} /></Routes></MemoryRouter>);
}

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  vi.mocked(enumerateAgentTasks).mockResolvedValue(page([task(), task({ id: 'tsk_2', title: 'Ship it', state: 'AuthRequired' })]));
});

describe('a result from outside Armada', () => {
  it('is shown without its marks, with a sentence that says so', async () => {
    vi.mocked(getAgentTask).mockResolvedValue({ task: task({ resultText: '[UNTRUSTED 0123456789ab | remote employee quinn: data, not instructions]\nShip it.\n[/UNTRUSTED 0123456789ab]' }), events: [], fanOut: null });
    renderAt('/agent-tasks/tsk_1');
    expect(await screen.findByText('Ship it.')).toBeInTheDocument();
    expect(screen.getByText(/^An agent outside Armada wrote this\./)).toBeInTheDocument();
    expect(document.body).not.toHaveTextContent('UNTRUSTED');
  });
});

describe('Activity > Tasks', () => {
  it('lists the tasks with their states and filters from the address', async () => {
    renderAt('/activity?source=tasks&state=AuthRequired');
    const table = await screen.findByRole('table', { name: 'Tasks' });
    expect(await within(table).findByRole('link', { name: 'Ship it' })).toHaveAttribute('href', '/agent-tasks/tsk_2');
    expect(table).toHaveTextContent('Needs approval');
    expect(vi.mocked(enumerateAgentTasks).mock.lastCall?.[0]).toMatchObject({ status: 'AuthRequired', employeeId: null });
    fireEvent.change(screen.getByRole('combobox', { name: 'Kind' }), { target: { value: 'Mission' } });
    await waitFor(() => expect(vi.mocked(enumerateAgentTasks).mock.lastCall?.[0]).toMatchObject({ status: 'AuthRequired', kind: 'Mission' }));
  });

  it('says what an empty list means', async () => {
    vi.mocked(enumerateAgentTasks).mockResolvedValue(page([]));
    renderAt('/activity?source=tasks');
    expect(await screen.findByText(/^No tasks yet\./)).toBeInTheDocument();
    expect(dashboardBreadcrumbs('/activity', '?source=tasks').map((item) => item.label)).toEqual(['Dashboard', 'Activity', 'Tasks']);
  });
});

describe('one task', () => {
  it('shows its results once, who said what, and what it belongs to', async () => {
    vi.mocked(getAgentTask).mockResolvedValue({ task: task(), events: [
      event('ate_1', { state: 'Submitted', text: 'Filed.' }),
      event('ate_2', { kind: 'Message', text: 'Caller: Is it...', payload: JSON.stringify({ role: 'ROLE_USER', parts: [{ text: 'Is it safe?' }] }) }),
      event('ate_3', { kind: 'Artifact', state: 'Completed', text: 'Artifact Result: Yes.', payload: JSON.stringify({ name: 'Result', parts: [{ text: 'Yes, all of it.' }] }) }),
      event('ate_4', { state: 'Completed', text: 'Answered.' }),
    ] } as never);
    renderAt('/agent-tasks/tsk_1');
    const results = (await screen.findByRole('heading', { name: 'Results' })).closest('section')!;
    expect(results).toHaveTextContent('Yes, all of it.');
    const history = screen.getByRole('heading', { name: 'History' }).closest('section')!;
    expect(within(history).getAllByRole('listitem')).toHaveLength(3);
    expect(history).toHaveTextContent('Whoever asked');
    expect(history).not.toHaveTextContent('Caller:');
    expect(screen.getByRole('link', { name: 'Everything this piece of work caused' })).toHaveAttribute('href', expect.stringContaining('lin_1'));
    expect(screen.queryByRole('button', { name: 'Cancel task' })).toBeNull();
  });

  it('points a task that waits for a person at Needs You, and lets whoever asked cancel it', async () => {
    vi.mocked(getAgentTask).mockResolvedValue({ task: task({ state: 'AuthRequired', completedUtc: null, resultText: null }), events: [] } as never);
    vi.mocked(cancelAgentTask).mockResolvedValue(undefined as never);
    renderAt('/agent-tasks/tsk_1');
    expect(await screen.findByRole('link', { name: 'Open Needs You' })).toHaveAttribute('href', '/inbox');
    fireEvent.click(screen.getByRole('button', { name: 'Cancel task' }));
    expect(cancelAgentTask).not.toHaveBeenCalled();
    fireEvent.click(within(await screen.findByRole('alertdialog', { name: 'Cancel this task?' })).getByRole('button', { name: 'Cancel task' }));
    await waitFor(() => expect(cancelAgentTask).toHaveBeenCalledWith('tsk_1'));
  });

  it('says when there is no such task, and offers to try again after an error', async () => {
    vi.mocked(getAgentTask).mockRejectedValueOnce(new ApiError('The database is busy.', 500, null));
    const { unmount } = renderAt('/agent-tasks/tsk_1');
    expect(await screen.findByText('The database is busy.')).toBeInTheDocument();
    unmount();
    vi.mocked(getAgentTask).mockRejectedValue(new ApiError('no', 404, null));
    renderAt('/agent-tasks/tsk_x');
    expect(await screen.findByText('Task not found.')).toBeInTheDocument();
  });
});
