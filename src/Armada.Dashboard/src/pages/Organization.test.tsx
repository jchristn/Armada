import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Employee, EmployeeRevision, OrganizationTreeNode } from 'armada-ai-client/types/models';
import {
  ApiError, enumerateEmployeeRevisions, enumerateEmployees, getEmployee, getEmployeeDuties, getEmployeeRevision, getOrganizationTree,
  getOrganizationAdvice, getPromptTemplate, listCaptains, enumerateFreezes, listPromptTemplates, previewRetire, restoreEmployee, retireEmployeeWithReason, rollbackEmployee, updateEmployee,
} from 'armada-ai-client';
import Configuration from './Configuration';
import EmployeeDetail from './EmployeeDetail';
import NotFound from './NotFound';
import OrganizationHub from './OrganizationHub';
import { NAVIGATION_MAP_URL } from '../lib/navTargets';
import { translateTemplate } from '../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    enumerateEmployees: vi.fn(), getEmployee: vi.fn(), getEmployeeTrackRecord: vi.fn(async () => ({ employeeId: 'emp_ann', employeeName: 'Ann', records: [], detection: [], findings: { raised: 0, upheld: 0, notUpheld: 0, unsettled: 0 }, precision: { count: 0, of: 0, rate: null, lower: null, upper: null } })), getEmployeeDuties: vi.fn(), getOrganizationTree: vi.fn(), enumerateEmployeeRevisions: vi.fn(),
    getEmployeeRevision: vi.fn(), rollbackEmployee: vi.fn(), previewRetire: vi.fn(), enumerateFreezes: vi.fn(), retireEmployeeWithReason: vi.fn(), restoreEmployee: vi.fn(), updateEmployee: vi.fn(), getPromptTemplate: vi.fn(),
    listCaptains: vi.fn(), listPromptTemplates: vi.fn(), getOrganizationAdvice: vi.fn(), listUsers: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
    getEmployeeSkills: vi.fn(async () => ({ employeeId: 'emp_ann', attached: [], reaching: [] })), enumerateTrials: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => (v ?? '').slice(0, 10),
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true, isAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
// Live updates need the WebSocket provider, which these page tests do not mount.
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../lib/useRuntimeLoginOptions', () => ({ useRuntimeLoginOptions: () => ({ logins: [], error: '' }) }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;

const employee = (id: string, name: string, over: Partial<Employee> = {}): Employee => ({
  id, tenantId: 'default', userId: null, name, title: null, description: null, parentEmployeeId: null, scope: 'TenantWide', shared: false, status: 'Active', isBuiltIn: false,
  duties: ['Build'], promptTemplateName: 'employee.worker', defaultCaptainId: null, captainPriorities: [], ladder: [], currentRevisionId: 'erv_2', createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
  ...over,
} as unknown as Employee);

const lead = employee('emp_lead', 'Lead', { title: 'Team lead', duties: ['Plan', 'Judge'] });
const ann = employee('emp_ann', 'Ann', { parentEmployeeId: 'emp_lead' });
const bob = employee('emp_bob', 'Bob', { parentEmployeeId: 'emp_lead', duties: ['General'], status: 'Frozen' });
const solo = employee('emp_solo', 'Solo', { duties: ['Test'] });
const node = (e: Employee, depth = 0, reports: OrganizationTreeNode[] = []): OrganizationTreeNode => ({ employee: e, depth, reports });
const trees = [node(lead, 0, [node(ann, 1), node(bob, 1)]), node(solo)];

const revision = (number: number, over: Partial<EmployeeRevision> = {}): EmployeeRevision => ({
  id: `erv_${number}`, tenantId: 'default', employeeId: 'emp_ann', number, state: 'Superseded', origin: 'Human', authorUserId: 'usr_1', authorEmployeeId: null, directedByUserId: null,
  reason: null, evidence: [], contentHash: 'h', restoredRevisionId: null, createdUtc: '2026-11-01T00:00:00Z',
  definition: { duties: ['Build'], promptTemplateName: 'employee.worker', captainPriorities: [], ladder: [], description: number === 1 ? 'First words' : 'Second words' },
  ...over,
} as unknown as EmployeeRevision);

function Where() {
  const location = useLocation();
  return <output data-testid="where">{location.pathname}{location.search}</output>;
}

function renderAt(address: string) {
  return render(
    <MemoryRouter initialEntries={[address]}>
      <Routes>
        <Route path="/organization" element={<OrganizationHub />} />
        <Route path="/employees/:id" element={<EmployeeDetail />} />
        <Route path="/configuration" element={<Configuration />} />
        <Route path="*" element={<NotFound />} />
      </Routes>
      <Where />
    </MemoryRouter>,
  );
}
const where = () => screen.getByTestId('where').textContent;

beforeEach(() => {
  localStorage.clear();
  vi.resetAllMocks();
  vi.mocked(getOrganizationTree).mockResolvedValue(page(trees));
  vi.mocked(getOrganizationAdvice).mockResolvedValue(page([]));
  vi.mocked(enumerateFreezes).mockResolvedValue(page([]));
  vi.mocked(enumerateEmployees).mockImplementation(async (query) => page([lead, ann, bob, solo].filter((e) => !query?.parentEmployeeId || e.parentEmployeeId === query.parentEmployeeId)));
  vi.mocked(getEmployee).mockImplementation(async (id: string) => [lead, ann, bob, solo].find((e) => e.id === id) as Employee);
  vi.mocked(getEmployeeDuties).mockResolvedValue({ employeeId: 'emp_ann', duties: [{ duty: 'Build', outputContract: 'Result', requiredSections: [], tools: [], verifies: false, runsAs: 'Mission' }] } as never);
  vi.mocked(listCaptains).mockResolvedValue(page([]));
  vi.mocked(listPromptTemplates).mockResolvedValue(page([{ name: 'employee.worker' }]));
  vi.mocked(getPromptTemplate).mockResolvedValue({ name: 'employee.worker', content: 'Do the work.' } as never);
  vi.mocked(enumerateEmployeeRevisions).mockResolvedValue(page([revision(2, { state: 'Active', reason: 'Clearer' }), revision(1)]));
});

describe('Org Chart', () => {
  // The outline: the chart, the default, has its own tests in OrgChartCanvas.test.tsx.
  beforeEach(() => localStorage.setItem('armada_org_chart_layout', 'outline'));
  const rows = () => screen.getAllByRole('treeitem').map((row) => within(row).getByRole('link', { hidden: true }).textContent);

  it('is the first tab, and shows everyone below their manager with duties and status', async () => {
    renderAt('/organization');
    expect(await screen.findByRole('tree', { name: 'Org Chart' })).toBeInTheDocument();
    expect(screen.getAllByRole('tab').map((tab) => tab.textContent)).toEqual(['Org Chart', 'Employees', 'Directory', 'Templates', 'Standing Orders', 'Peers']);
    expect(rows()).toEqual(['Lead', 'Ann', 'Bob', 'Solo']);
    expect(screen.getAllByRole('treeitem')[2]).toHaveAttribute('aria-level', '2');
    expect(screen.getAllByRole('treeitem')[2]).toHaveTextContent('Frozen');
    expect(screen.getByText('General')).toHaveAttribute('title', expect.stringContaining('no output contract'));
    expect(screen.getAllByText('answers to a person')).toHaveLength(2);
  });

  it('moves, closes, opens and follows with the keyboard', async () => {
    renderAt('/organization');
    const tree = await screen.findByRole('tree');
    const press = (key: string) => fireEvent.keyDown(tree, { key });
    press('ArrowDown');
    expect(screen.getAllByRole('treeitem')[1]).toHaveFocus();
    press('ArrowLeft');
    expect(screen.getAllByRole('treeitem')[0]).toHaveFocus();
    press('ArrowLeft');
    expect(rows()).toEqual(['Lead', 'Solo']);
    expect(screen.getByText('2 below')).toBeInTheDocument();
    press('ArrowRight');
    press('End');
    expect(screen.getAllByRole('treeitem')[3]).toHaveFocus();
    press('Enter');
    expect(where()).toBe('/employees/emp_solo');
  });

  it('asks for retired employees only when the box is ticked', async () => {
    renderAt('/organization');
    await screen.findByRole('tree');
    expect(vi.mocked(getOrganizationTree).mock.lastCall?.[0]).toMatchObject({ includeRetired: false });
    fireEvent.click(screen.getByRole('checkbox', { name: 'Show retired' }));
    await waitFor(() => expect(vi.mocked(getOrganizationTree).mock.lastCall?.[0]).toMatchObject({ includeRetired: true }));
  });

  it('says so when there is nobody, and offers a retry when it failed', async () => {
    vi.mocked(getOrganizationTree).mockResolvedValue(page([]));
    const { unmount } = renderAt('/organization');
    expect(await screen.findByText('No employees yet')).toBeInTheDocument();
    unmount();
    vi.mocked(getOrganizationTree).mockRejectedValueOnce(new ApiError('The Admiral is busy', 503, null)).mockResolvedValue(page(trees));
    renderAt('/organization');
    expect(await screen.findByText('The Admiral is busy')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Retry' }));
    expect(await screen.findByRole('tree')).toBeInTheDocument();
  });
});

describe('Employees', () => {
  it('lists name, duties and manager, and is where the persona addresses of Configuration lead', async () => {
    renderAt('/configuration?tab=personas');
    expect(await screen.findByRole('link', { name: 'Ann' })).toHaveAttribute('href', '/employees/emp_ann');
    expect(where()).toBe('/organization?tab=employees');
    const row = screen.getByRole('link', { name: 'Ann' }).closest('tr') as HTMLElement;
    expect(row).toHaveTextContent('Build');
    expect(row).toHaveTextContent('Lead');
  });
});

describe('Employee page', () => {
  it('shows the manager and what each duty asks for', async () => {
    renderAt('/employees/emp_ann');
    expect(await screen.findByRole('link', { name: 'Lead' })).toHaveAttribute('href', '/employees/emp_lead');
    expect(screen.getAllByRole('tab').map((tab) => tab.textContent)).toEqual(['Overview', 'Definition', 'Permissions', 'Activity', 'History', 'Agent Card']);
    expect(await screen.findByText('Changes the code and submits a result.')).toBeInTheDocument();
  });

  it('suggests choosing a duty when one has only General', async () => {
    vi.mocked(getEmployeeDuties).mockResolvedValue({ employeeId: 'emp_bob', duties: [{ duty: 'General', outputContract: null, requiredSections: [], tools: [], verifies: false, runsAs: 'Mission' }] } as never);
    renderAt('/employees/emp_bob');
    expect(await screen.findByText(/General has no output contract, so Armada cannot check/)).toBeInTheDocument();
    expect(screen.getByText(/This employee is frozen\./)).toBeInTheDocument();
    expect(await screen.findByText('No output contract')).toBeInTheDocument();
  });

  it('edits the definition, and sends no name or manager that did not change', async () => {
    vi.mocked(updateEmployee).mockResolvedValue({ ...ann, description: 'New words' });
    renderAt('/employees/emp_ann');
    fireEvent.click(await screen.findByRole('button', { name: 'Edit' }));
    const dialog = await screen.findByRole('dialog', { name: 'Edit Employee' });
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Description' }), { target: { value: 'New words' } });
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Reason for the change' }), { target: { value: 'Clearer' } });
    fireEvent.submit(dialog.querySelector('form') as HTMLFormElement);
    await waitFor(() => expect(updateEmployee).toHaveBeenCalled());
    const [id, body] = vi.mocked(updateEmployee).mock.calls[0];
    expect(id).toBe('emp_ann');
    expect(body).toMatchObject({ description: 'New words', reason: 'Clearer', duties: ['Build'] });
    expect(body).not.toHaveProperty('name');
    expect(body).not.toHaveProperty('parentEmployeeId');
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  });

  it('opens the first revision from History and goes back to it', async () => {
    vi.mocked(rollbackEmployee).mockResolvedValue(ann as never);
    renderAt('/employees/emp_ann?tab=history');
    const table = await screen.findByRole('table', { name: 'Revisions' });
    await within(table).findByText('Clearer');
    fireEvent.click(within(table).getByText('1'));
    const first = await screen.findByRole('dialog', { name: 'Revision 1' });
    expect(first).toHaveTextContent('This is the first revision.');
    expect(first).toHaveTextContent('First words');
    fireEvent.click(within(first).getByRole('button', { name: 'Roll Back to This' }));
    const confirm = await screen.findByRole('dialog', { name: 'Roll back Ann to revision 1' });
    fireEvent.click(within(confirm).getByRole('button', { name: 'Roll back' }));
    await waitFor(() => expect(rollbackEmployee).toHaveBeenCalledWith('emp_ann', 1, {}));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  });

  it('compares a revision with the one before it, and the one in use cannot be rolled back to', async () => {
    renderAt('/employees/emp_ann?tab=history');
    fireEvent.click(await screen.findByText('Clearer'));
    const dialog = await screen.findByRole('dialog', { name: 'Revision 2' });
    expect(getEmployeeRevision).not.toHaveBeenCalled();
    const change = within(dialog).getAllByRole('listitem')[0];
    expect(change).toHaveTextContent('First words');
    expect(change).toHaveTextContent('Second words');
    expect(within(dialog).queryByRole('button', { name: 'Roll Back to This' })).toBeNull();
  });

  it('a freeze on a team shows on the list and on the page of everyone below it', async () => {
    vi.mocked(enumerateFreezes).mockResolvedValue(page([{ id: 'frz_1', scope: 'Subtree', scopeId: 'emp_lead', state: 'Active', reason: 'Incident review' }]));
    renderAt('/organization?tab=employees');
    const row = (await screen.findByRole('link', { name: 'Ann' })).closest('tr') as HTMLElement;
    expect(await within(row).findByText('Frozen')).toBeInTheDocument();
    cleanup();
    renderAt('/employees/emp_ann');
    expect(await screen.findByText(/This employee is frozen\..*Incident review/)).toBeInTheDocument();
  });

  it('retires a manager only once somebody takes over the team', async () => {
    const preview = {
      employeeId: 'emp_lead', employeeName: 'Lead', successorId: null, successorName: null, directReports: [{ id: 'emp_ann', name: 'Ann', title: null }],
      openWork: [{ kind: 'Mission', id: 'msn_1', title: 'Fix the login', status: 'InProgress' }], standingOrders: [], secretGrants: [],
      authority: [{ itemId: 'aui_1', employeeId: 'emp_lead', employeeName: 'Lead', kind: 'Dispatch', reason: '' }], refusals: [{ code: 'SuccessorRequired', message: 'Name a successor.' }],
    };
    vi.mocked(previewRetire).mockImplementation(async (_, body) => (body?.successorId ? { ...preview, successorId: 'emp_ann', successorName: 'Ann', refusals: [] } : preview) as never);
    vi.mocked(retireEmployeeWithReason).mockResolvedValue({ kind: 'Retire', employee: { ...lead, status: 'Retired' }, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 } as never);
    renderAt('/employees/emp_lead');
    fireEvent.click(await screen.findByRole('button', { name: /actions/i }));
    fireEvent.click(await screen.findByRole('menuitem', { name: 'Retire' }));
    const dialog = await screen.findByRole('dialog', { name: 'Retire Lead' });
    const heir = await within(dialog).findByRole('combobox');
    expect(within(dialog).getByRole('button', { name: 'Retire' })).toBeDisabled();
    expect(await within(dialog).findByText('Fix the login')).toBeInTheDocument();
    expect(within(dialog).queryByText('Name a successor.')).toBeNull();
    fireEvent.change(heir, { target: { value: 'emp_ann' } });
    expect(await within(dialog).findByText('Its direct reports move to Ann:')).toBeInTheDocument();
    expect(within(dialog).getByText('Permissions that stop with it:').parentElement).toHaveTextContent('Start work');
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Reason (optional)' }), { target: { value: 'Team merged' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Retire' }));
    await waitFor(() => expect(retireEmployeeWithReason).toHaveBeenCalledWith('emp_lead', { successorId: 'emp_ann', reason: 'Team merged' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  });

  it('does not retire while the server refuses it, and says why', async () => {
    vi.mocked(previewRetire).mockResolvedValue({
      employeeId: 'emp_ann', employeeName: 'Ann', successorId: null, successorName: null, directReports: [], openWork: [], standingOrders: [], secretGrants: [], authority: [],
      refusals: [{ code: 'Forbidden', message: 'Only its owner may retire it.' }],
    } as never);
    renderAt('/employees/emp_ann');
    fireEvent.click(await screen.findByRole('button', { name: /actions/i }));
    fireEvent.click(await screen.findByRole('menuitem', { name: 'Retire' }));
    const dialog = await screen.findByRole('dialog', { name: 'Retire Ann' });
    expect(await within(dialog).findByText('Only its owner may retire it.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Retire' })).toBeDisabled();
  });

  it('brings a retired employee back once it is confirmed', async () => {
    vi.mocked(getEmployee).mockResolvedValue({ ...ann, status: 'Retired' });
    vi.mocked(restoreEmployee).mockResolvedValue({ kind: 'Restore', employee: ann, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 } as never);
    renderAt('/employees/emp_ann');
    fireEvent.click(await screen.findByRole('button', { name: /actions/i }));
    fireEvent.click(await screen.findByRole('menuitem', { name: 'Bring back' }));
    fireEvent.click(within(await screen.findByRole('alertdialog', { name: 'Bring Ann back?' })).getByRole('button', { name: 'Bring back' }));
    await waitFor(() => expect(restoreEmployee).toHaveBeenCalledWith('emp_ann'));
    expect(await screen.findByRole('button', { name: 'Edit' })).toBeInTheDocument();
  });

  it('a retired employee has no Edit button, and one that is gone has a way back', async () => {
    vi.mocked(getEmployee).mockResolvedValue({ ...ann, parentEmployeeId: null, status: 'Retired' });
    const { unmount } = renderAt('/employees/emp_ann');
    expect(await screen.findByText(/This employee is retired/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Edit' })).toBeNull();
    unmount();
    vi.mocked(getEmployee).mockRejectedValue(new ApiError('Gone', 404, null));
    renderAt('/employees/emp_x');
    expect(await screen.findByText('Employee not found.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open Employees' })).toHaveAttribute('href', '/organization?tab=employees');
  });
});

describe('Not Found', () => {
  it('an address that 1.x had replaced opens it, with a link to the navigation map', () => {
    renderAt('/fleets');
    expect(screen.getByRole('link', { name: 'Open the navigation map' })).toHaveAttribute('href', NAVIGATION_MAP_URL);
  });
});
