import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { AgentCardDetail, AuthorityItem, Employee, RetuneTrial } from 'armada-ai-client/types/models';
import {
  ApiError, createAgentTask, createConversation, enumerateAuthority, enumerateTrials, getAgentCard, getEmployee, getEmployeeSkills, listSkills, previewAuthority, setEmployeeSkills, stopTrial, updateAgentCard,
} from 'armada-ai-client';
import EmployeeDetail from './EmployeeDetail';
import { translateTemplate } from '../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const empty = async () => ({ objects: [], totalRecords: 0 });
  return {
    ...actual,
    getEmployee: vi.fn(), getEmployeeTrackRecord: vi.fn(async () => ({ employeeId: 'emp_ann', employeeName: 'Ann', records: [], detection: [], findings: { raised: 0, upheld: 0, notUpheld: 0, unsettled: 0 }, precision: { count: 0, of: 0, rate: null, lower: null, upper: null } })), getEmployeeDuties: vi.fn(async () => ({ employeeId: 'emp_ann', duties: [] })), enumerateEmployees: vi.fn(empty), listCaptains: vi.fn(empty), listUsers: vi.fn(empty),
    listFleets: vi.fn(empty), listVessels: vi.fn(empty), getPromptTemplate: vi.fn(async () => ({ name: 'employee.worker', content: 'Do it.', category: 'Employee', isBuiltIn: true })), enumerateEmployeeRevisions: vi.fn(empty),
    getAgentCard: vi.fn(), updateAgentCard: vi.fn(), getEmployeeSkills: vi.fn(), setEmployeeSkills: vi.fn(), listSkills: vi.fn(), enumerateTrials: vi.fn(), stopTrial: vi.fn(),
    enumerateAuthority: vi.fn(), previewAuthority: vi.fn(), createAgentTask: vi.fn(), createConversation: vi.fn(), enumerateAgentActs: vi.fn(empty),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => (v ? 'yesterday' : ''),
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true, isAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../lib/useRuntimeLoginOptions', () => ({ useRuntimeLoginOptions: () => ({ logins: [], error: '' }) }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const ann = {
  id: 'emp_ann', tenantId: 'default', name: 'Ann', title: 'Engineer', parentEmployeeId: null, scope: 'TenantWide', shared: false, status: 'Active', isBuiltIn: false, hasOffice: false,
  duties: ['Build'], promptTemplateName: 'employee.worker', captainPriorities: [], ladder: [], currentRevisionId: 'erv_2', createdUtc: '2026-11-01T00:00:00Z',
} as unknown as Employee;

const card = (over: Partial<AgentCardDetail> = {}): AgentCardDetail => ({
  employeeId: 'emp_ann', handle: 'ann', exposure: 'None', revisionNumber: 2,
  card: {
    name: 'Ann', description: 'Builds things.', supportedInterfaces: [], version: '2', capabilities: {} as never, defaultInputModes: ['text/plain'], defaultOutputModes: ['text/plain'],
    skills: [{ id: 'duty-build', name: 'Build', description: 'Changes the code.', tags: ['build'], examples: [] }],
  },
  overrides: {},
  lint: { passed: false, sizeBytes: 900, limitBytes: 16384, findings: [{ code: 'SkillWithoutExample', field: 'skills[0]', message: 'Add an example.' }] },
  ...over,
});

const item = (id: string, over: Partial<AuthorityItem> = {}): AuthorityItem => ({
  id, tenantId: 'default', employeeId: 'emp_ann', kind: 'Dispatch', scopes: [{ kind: 'Vessel', value: '*' }], delegable: false, parallelLimit: null, headcountLimit: null, depthLimit: null,
  grantedByUserId: 'usr_1', grantedByEmployeeId: null, sourceItemId: null, reason: null, expiresUtc: null, revokedUtc: null, revokedByUserId: null, stoppedNoticeUtc: null, state: 'Active',
  createdUtc: '2026-12-01T00:00:00Z', fromProposalId: null, lastUsedUtc: null, ...over,
});

const trial = (over: Partial<RetuneTrial> = {}): RetuneTrial => ({
  id: 'trl_1', tenantId: 'default', employeeId: 'emp_ann', kind: 'Trial', state: 'Running', outcome: null, revisionId: 'erv_3', revisionNumber: 3, baselineRevisionId: 'erv_2', origin: 'SelfInitiated',
  sharePercent: 20, windowMissions: 10, deadlineUtc: null, sourceMissionIds: [], packId: null, voyageId: null, candidateRuns: 2, candidatePassed: 2, baselineRuns: 5, baselinePassed: 3,
  summary: null, reason: 'Fewer flaky tests', createdUtc: '2026-12-17T00:00:00Z', finishedUtc: null, ...over,
});

function Where() {
  const location = useLocation();
  return <output data-testid="where">{location.pathname}</output>;
}

function renderAt(address: string) {
  return render(
    <MemoryRouter initialEntries={[address]}>
      <Routes><Route path="/employees/:id" element={<EmployeeDetail />} /><Route path="/conversations/:id" element={<p>conversation</p>} /></Routes>
      <Where />
    </MemoryRouter>,
  );
}

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  vi.mocked(getEmployee).mockResolvedValue(ann);
  vi.mocked(getAgentCard).mockResolvedValue(card());
  vi.mocked(getEmployeeSkills).mockResolvedValue({ employeeId: 'emp_ann', attached: [{ id: 'skl_1', name: 'Playwright', description: null } as never], reaching: [{ id: 'skl_2', name: 'House style', description: 'For everyone' } as never] });
  vi.mocked(listSkills).mockResolvedValue(page([{ id: 'skl_1', name: 'Playwright', active: true }, { id: 'skl_3', name: 'Accessibility', active: true }, { id: 'skl_4', name: 'Old', active: false }]));
  vi.mocked(enumerateTrials).mockResolvedValue(page([trial(), trial({ id: 'trl_0', state: 'Finished', outcome: 'Inconclusive', revisionNumber: 2, kind: 'Shadow' })]));
  vi.mocked(previewAuthority).mockResolvedValue({ employeeId: 'emp_ann', employeeName: 'Ann', lines: [], containment: null, notCovered: [] });
  vi.mocked(enumerateAuthority).mockResolvedValue(page([
    item('aui_approved', { fromProposalId: 'prp_1', lastUsedUtc: '2026-12-17T00:00:00Z' }),
    // The server leaves out what is not set.
    item('aui_idle', { kind: 'Hire', delegable: true, headcountLimit: 3, parallelLimit: undefined }),
  ]));
});

describe('Employee page groups', () => {
  it('Agent Card: the lint, overrides written over the generated card, and the JSON', async () => {
    vi.mocked(updateAgentCard).mockImplementation(async (_id, overrides) => card({ overrides, lint: { passed: true, sizeBytes: 950, limitBytes: 16384, findings: [] } }));
    renderAt('/employees/emp_ann?tab=agent-card');
    expect(await screen.findByText('A skill has no example.')).toBeInTheDocument();
    expect(screen.getByLabelText('The card as JSON', { selector: 'pre' })).toHaveTextContent('"duty-build"');
    fireEvent.change(screen.getAllByRole('textbox', { name: 'Description' })[0], { target: { value: 'Builds the dashboard.' } });
    fireEvent.change(screen.getByRole('textbox', { name: 'Examples, one per line' }), { target: { value: 'Add a page\n\nFix a test' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(updateAgentCard).toHaveBeenCalledWith('emp_ann', { description: 'Builds the dashboard.', skills: [{ id: 'duty-build', examples: ['Add a page', 'Fix a test'] }] }));
    expect(await screen.findByText('The card passes.')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Restore the generated card' }));
    await waitFor(() => expect(updateAgentCard).toHaveBeenLastCalledWith('emp_ann', {}));
  });

  it('Definition: the skills attached and reaching it, and changing them', async () => {
    vi.mocked(setEmployeeSkills).mockResolvedValue({ employeeId: 'emp_ann', attached: [{ id: 'skl_3', name: 'Accessibility', description: null } as never], reaching: [] });
    renderAt('/employees/emp_ann?tab=definition');
    expect(await screen.findByRole('link', { name: 'Playwright' })).toHaveAttribute('href', '/skills/skl_1');
    expect(screen.getByRole('link', { name: 'House style' })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Change skills' }));
    const dialog = await screen.findByRole('dialog', { name: 'Skills' });
    await within(dialog).findByRole('checkbox', { name: /Accessibility/ });
    expect(within(dialog).queryByRole('checkbox', { name: /Old/ })).toBeNull();
    fireEvent.click(within(dialog).getByRole('checkbox', { name: /Playwright/ }));
    fireEvent.click(within(dialog).getByRole('checkbox', { name: /Accessibility/ }));
    fireEvent.click(within(dialog).getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(setEmployeeSkills).toHaveBeenCalledWith('emp_ann', ['skl_3']));
    expect(await screen.findByRole('link', { name: 'Accessibility' })).toBeInTheDocument();
  });

  it('History: trials beside the revisions, and stopping one', async () => {
    vi.mocked(stopTrial).mockResolvedValue(trial({ state: 'Stopped' }));
    renderAt('/employees/emp_ann?tab=history');
    const table = await screen.findByRole('table', { name: 'Trials' });
    expect(await within(table).findByText('Inconclusive: too few missions to tell.')).toBeInTheDocument();
    expect(table).toHaveTextContent('Draft 2 of 2, in use 3 of 5');
    expect(table).toHaveTextContent('Shadow run, read only');
    fireEvent.click(within(table).getByRole('button', { name: 'Stop' }));
    const dialog = await screen.findByRole('dialog', { name: 'Stop the trial of revision 3' });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Stop' }));
    await waitFor(() => expect(stopTrial).toHaveBeenCalledWith('trl_1', null));
    expect(enumerateTrials).toHaveBeenCalledWith(expect.objectContaining({ employeeId: 'emp_ann' }));
  });

  it('Permissions: which came from an approval card, which were never used, and what it could pass down', async () => {
    renderAt('/employees/emp_ann?tab=authority');
    const table = await screen.findByRole('table', { name: 'Permissions given' });
    await within(table).findByText('From an approval card');
    const rows = within(table).getAllByRole('row');
    expect(rows[1]).toHaveTextContent('From an approval card');
    expect(rows[1]).toHaveTextContent('Last used yesterday');
    expect(rows[2]).toHaveTextContent('Never used');
    expect(rows[2]).toHaveTextContent('at most 3 employees');
    expect(table).not.toHaveTextContent('at a time');
    const passDown = await screen.findByRole('heading', { name: 'What it could pass down' });
    expect(passDown.parentElement).toHaveTextContent('Add employees to its team');
    expect(passDown.parentElement).not.toHaveTextContent('Start work');
  });

  it('Talk opens a new conversation with an employee that has no office', async () => {
    vi.mocked(createConversation).mockResolvedValue({ id: 'cnv_9' } as never);
    renderAt('/employees/emp_ann');
    fireEvent.click(await screen.findByRole('button', { name: 'Talk' }));
    await waitFor(() => expect(createConversation).toHaveBeenCalledWith({ employeeId: 'emp_ann', captainId: null, title: 'Talk with Ann' }));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/conversations/cnv_9'));
  });

  it('A remote employee gets a task in place of a conversation; a refusal keeps what was written', async () => {
    vi.mocked(getEmployee).mockResolvedValue({ ...ann, runtimeKind: 'Remote' } as never);
    vi.mocked(createAgentTask).mockRejectedValueOnce(new ApiError('Ann is a remote employee whose agent takes no work now (CardChanged).', 409, null)).mockResolvedValue({ id: 'tsk_4' } as never);
    renderAt('/employees/emp_ann');
    fireEvent.click(await screen.findByRole('button', { name: 'Send a task' }));
    expect(screen.queryByRole('button', { name: 'Talk' })).toBeNull();
    const dialog = await screen.findByRole('dialog', { name: 'Send a task to Ann' });
    const send = within(dialog).getByRole('button', { name: 'Send' });
    expect(send).toBeDisabled();
    const box = within(dialog).getByRole('textbox', { name: 'What should it do or answer?' });
    expect(box).toHaveAccessibleDescription(/leaves Armada and goes to the agent behind Ann/);
    fireEvent.change(box, { target: { value: ' Is it ready? ' } });
    fireEvent.click(send);
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('takes no work now');
    expect(box).toHaveValue(' Is it ready? ');
    fireEvent.click(send);
    await waitFor(() => expect(createAgentTask).toHaveBeenLastCalledWith({ employee: 'emp_ann', text: 'Is it ready?' }));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/agent-tasks/tsk_4'));
  });
});
