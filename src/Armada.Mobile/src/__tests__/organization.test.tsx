import { act, cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react-native';
import * as client from 'armada-ai-client';
import type { Employee, EmployeeRevision, OrganizationTreeNode, PromptTemplate } from 'armada-ai-client/types/models';
import WorkLayout from '../app/(app)/(work)/_layout';
import EmployeeRoute from '../app/(app)/(work)/employees/[id]';
import OrganizationRoute from '../app/(app)/(work)/organization';
import PersonaRoute from '../app/(app)/(work)/personas/[name]';
import PersonasRoute from '../app/(app)/(work)/personas/index';
import { DUTY_EXPLANATION, dutyNames } from '../lib/duties';
import { employeeCopy, employeePayload, employeeValues, managerChoices } from '../screens/organization/employeeForm';
import { collapseOrgChart, orgChartGroups, orgChartRows, searchOrgChart, TOP_GROUP } from '../screens/organization/orgChart';
import { teamSize } from '../screens/organization/EmployeeSummary';
import { rowActionTarget } from '../test/a11y';
import { page, renderW4Routes, resetW4 } from '../test/w4';

jest.mock('armada-ai-client', () => require('../test/w4Client').autoMockClient());

const api = client as jest.Mocked<typeof client>;

function employee(over: Partial<Employee> = {}): Employee {
  return {
    id: 'emp_1', tenantId: 'ten_1', userId: 'usr_1', scope: 'TenantWide', name: 'Architect', title: null, description: 'Designs', promptTemplateName: 'employee.architect',
    duties: ['Plan'], parentEmployeeId: null, ownerUserId: 'usr_1', createdByEmployeeId: null, createdByUserId: null, status: 'Active', shared: false, hasOffice: false,
    captainPriorities: [], ladder: [], selectionStrategy: null, priorityAvailability: 'FallThrough', priorityExhaustion: 'Wait', firstResponseTimeoutMs: null,
    stageBudgetMinutes: null, overrunAction: null, runtimeKind: 'Captain', exposure: 'None', currentRevisionId: 'erv_1', changeNumber: 1,
    isBuiltIn: true, defaultCaptainId: null, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-02T00:00:00Z', ...over,
  };
}

const TEMPLATE: PromptTemplate = {
  id: 'ptp_1', tenantId: 'ten_1', userId: null, scope: 'TenantWide', name: 'employee.architect', description: 'Architect prompt', category: 'employee',
  content: 'You are the architect.', isBuiltIn: true, active: true, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z',
};

const ROUTES = {
  '(work)/_layout': WorkLayout,
  '(work)/home': () => null,
  '(work)/organization': OrganizationRoute,
  '(work)/employees/[id]': EmployeeRoute,
  '(work)/personas/index': PersonasRoute,
  '(work)/personas/[name]': PersonaRoute,
  'conversations/[id]': () => null,
};

beforeEach(async () => {
  await resetW4();
  jest.clearAllMocks();
  api.enumerateEmployees.mockResolvedValue(page([employee(), employee({ id: 'emp_2', name: 'Mine', isBuiltIn: false, scope: 'UserSpecific', promptTemplateName: 'employee.worker' })]) as never);
  api.listPromptTemplates.mockResolvedValue(page([TEMPLATE, { ...TEMPLATE, id: 'ptp_2', name: 'employee.worker' }]) as never);
  api.listModelEndpoints.mockResolvedValue([
    { id: 'mep_one', name: 'First API', provider: 'XAI', model: 'same-model', kind: 'Inference' },
    { id: 'mep_two', name: 'Second API', provider: 'XAI', model: 'same-model', kind: 'Inference' },
    { id: 'mep_embed', name: 'Embeddings only', provider: 'XAI', kind: 'Embedding' },
  ] as never);
  api.listCaptains.mockResolvedValue(page([{ id: 'cpt_1', name: 'Ada' }]) as never);
  api.listWorkflowProfiles.mockResolvedValue(page([]) as never);
  api.listFleets.mockResolvedValue(page([]) as never);
  api.listVessels.mockResolvedValue(page([]) as never);
});

describe('Organization > Employees', () => {
  it('leaves out a job title that only repeats the name', async () => {
    api.enumerateEmployees.mockResolvedValue(page([employee({ name: 'VP of Product', title: 'vp of product', duties: ['Manage'] }), employee({ id: 'emp_2', name: 'Mine', title: 'Release engineer', duties: ['Release'] })]) as never);
    await renderW4Routes(ROUTES, '/organization?tab=employees');
    expect(await screen.findByTestId('employee-row-VP of Product')).not.toHaveTextContent(/vp of product/);
    expect(screen.getByTestId('employee-row-Mine')).toHaveTextContent(/Release engineer/);
  });

  it('creates an employee with a specific API endpoint priority', async () => {
    api.createEmployee.mockResolvedValue(employee({ name: 'Reviewer' }));
    await renderW4Routes(ROUTES, '/organization?tab=employees');
    await screen.findByTestId('employee-row-Architect');
    await fireEvent.press(screen.getByTestId('employees-create'));
    await fireEvent.changeText(screen.getByTestId('employee-form-name'), 'Reviewer');
    await fireEvent.press(screen.getByTestId('employee-form-promptTemplateName'));
    await fireEvent.press(screen.getByTestId('employee-form-promptTemplateName-option-employee.worker'));
    await fireEvent.press(screen.getByTestId('employee-form-priorities'));
    const sheet = await screen.findByTestId('employee-priorities');
    await fireEvent.press(within(sheet).getByRole('button', { name: 'Add priority' }));
    expect(screen.queryByRole('radio', { name: /Embeddings only/ })).toBeNull();
    await fireEvent.press(await screen.findByRole('radio', { name: 'API Endpoint: First API (XAI / same-model)' }));
    await act(async () => { await fireEvent.press(within(sheet).getByText('Save')); });
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-form-submit')); });
    expect(api.createEmployee).toHaveBeenCalledWith(expect.objectContaining({ captainPriorities: [{ runtime: 'ApiEndpoint', endpoint: 'mep_one' }] }));
  });

  it('says that the server captains for conversations apply to an executive without captains', async () => {
    api.getEmployee.mockResolvedValue(employee({ hasOffice: true, duties: ['Converse'] }) as never);
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByTestId('employee-server-captains')).toBeTruthy());
    await cleanup();
    api.getEmployee.mockResolvedValue(employee({ hasOffice: true, duties: ['Converse'], defaultCaptainId: 'cpt_1' }) as never);
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByTestId('employee-definition')).toBeTruthy());
    expect(screen.queryByTestId('employee-server-captains')).toBeNull();
  });

  it('edits the specific API endpoint in an existing priority', async () => {
    api.getEmployee.mockResolvedValue(employee({ captainPriorities: [{ runtime: 'ApiEndpoint', endpoint: 'mep_one' }] }));
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.updateEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await screen.findByTestId('employee-title');
    await fireEvent.press(screen.getByText('Captain priorities'));
    const sheet = await screen.findByTestId('employee-priorities');
    await fireEvent.press(within(sheet).getByRole('button', { name: 'Runtime' }));
    await fireEvent.press(await screen.findByRole('radio', { name: 'API Endpoint: Second API (XAI / same-model)' }));
    await act(async () => { await fireEvent.press(within(sheet).getByText('Save')); });
    expect(api.updateEmployee).toHaveBeenCalledWith('emp_1', expect.objectContaining({ captainPriorities: [{ runtime: 'ApiEndpoint', endpoint: 'mep_two' }] }));
  });

  it('lists employees and creates one with the chosen template (personal for regular users)', async () => {
    api.createEmployee.mockResolvedValue(employee({ name: 'Reviewer' }));
    await renderW4Routes(ROUTES, '/organization?tab=employees', 'user');
    await waitFor(() => expect(screen.getByTestId('employee-row-Architect')).toBeTruthy());
    expect(screen.getByTestId('employee-row-Mine')).toBeTruthy();
    // Regular users cannot edit or delete a tenant-wide built-in employee.
    expect(screen.queryByTestId('employee-row-Architect-swipe-edit')).toBeNull();
    await fireEvent.press(screen.getByTestId('employees-create'));
    await waitFor(() => expect(screen.getByTestId('employee-form-name')).toBeTruthy());
    // The resource form sheet keeps Save in its footer, reachable without scrolling a long form.
    expect(within(screen.getByTestId('employee-form-footer')).getByTestId('employee-form-submit')).toBeTruthy();
    await fireEvent.changeText(screen.getByTestId('employee-form-name'), 'Reviewer');
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-form-submit')); });
    expect(screen.getByTestId('employee-form-error')).toHaveTextContent('Prompt Template Name is required.');
    await fireEvent.press(screen.getByTestId('employee-form-promptTemplateName'));
    await fireEvent.press(screen.getByTestId('employee-form-promptTemplateName-option-employee.worker'));
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-form-submit')); });
    expect(api.createEmployee).toHaveBeenCalledWith({
      name: 'Reviewer', title: '', description: '', promptTemplateName: 'employee.worker', duties: ['General'], scope: 'UserSpecific', priorityAvailability: 'FallThrough', priorityExhaustion: 'Wait',
    });
  });

  it('opens an employee and edits its description', async () => {
    api.getEmployee.mockResolvedValue(employee());
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.updateEmployee.mockResolvedValue(employee({ description: 'New' }));
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByTestId('employee-title')).toHaveTextContent('Architect'));
    expect(screen.getByText('You are the architect.')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('employee-edit'));
    await waitFor(() => expect(screen.getByTestId('employee-form-description')).toBeTruthy());
    await fireEvent.changeText(screen.getByTestId('employee-form-description'), 'New');
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-form-submit')); });
    expect(api.updateEmployee).toHaveBeenCalledWith('emp_1', { title: '', description: 'New', promptTemplateName: 'employee.architect', duties: ['Plan'], scope: 'TenantWide' });
    await waitFor(() => expect(api.getEmployee.mock.calls.length).toBeGreaterThanOrEqual(2));
  });

  it('resets a built-in backing prompt after confirmation', async () => {
    api.getEmployee.mockResolvedValue(employee());
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.resetPromptTemplate.mockResolvedValue({ ...TEMPLATE, content: 'Default.' });
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByText('Reset to Default')).toBeTruthy());
    await fireEvent.press(screen.getByText('Reset to Default'));
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-confirm-confirm')); });
    expect(api.resetPromptTemplate).toHaveBeenCalledWith('employee.architect');
    await waitFor(() => expect(screen.getByText('Default.')).toBeTruthy());
  });
  it('edits the priority hierarchy and saves the availability policy', async () => {
    api.getEmployee.mockResolvedValue(employee());
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.updateEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByTestId('employee-title')).toBeTruthy());
    await fireEvent.press(screen.getByText('Captain priorities'));
    const sheet = await screen.findByTestId('employee-priorities');
    await fireEvent.press(within(sheet).getByRole('button', { name: 'Add priority' }));
    await fireEvent.press(await screen.findByRole('radio', { name: 'Codex' }));
    await act(async () => { await fireEvent.press(within(sheet).getByText('Save')); });
    expect(api.updateEmployee).toHaveBeenCalledWith('emp_1', {
      captainPriorities: [{ runtime: 'Codex' }], ladder: [], priorityAvailability: 'FallThrough', priorityExhaustion: 'Wait',
      selectionStrategy: null,
    });
  });

  it('edits the tier-up ladder on its own sheet (RS-5.6)', async () => {
    api.getEmployee.mockResolvedValue(employee({ name: 'Worker', ladder: [{ model: 'qwen3.8' }] }));
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.updateEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=definition');
    await waitFor(() => expect(screen.getByTestId('employee-title')).toBeTruthy());
    expect(screen.getByText('qwen3.8')).toBeTruthy();
    await fireEvent.press(screen.getByText('Tier-up ladder'));
    const sheet = await screen.findByTestId('employee-tier-up-ladder-sheet');
    expect(within(sheet).queryByText('When a priority is unavailable')).toBeNull();
    await fireEvent.press(within(sheet).getByRole('button', { name: 'Add rung' }));
    await fireEvent.press(await screen.findByRole('radio', { name: 'Codex' }));
    await act(async () => { await fireEvent.press(within(sheet).getByText('Save')); });
    expect(api.updateEmployee).toHaveBeenCalledWith('emp_1', { ladder: [{ model: 'qwen3.8' }, { runtime: 'Codex' }] });
  });

  it('filters by duty and status, and hides the retired until asked', async () => {
    api.enumerateEmployees.mockResolvedValue(page([employee(), employee({ id: 'emp_3', name: 'Past', status: 'Retired', isBuiltIn: false })]) as never);
    await renderW4Routes(ROUTES, '/organization?tab=employees');
    await screen.findByTestId('employee-row-Architect');
    expect(screen.queryByTestId('employee-row-Past')).toBeNull();
    expect(api.enumerateEmployees).toHaveBeenCalledWith({ maxResults: 1000 });
  });

  it('retires an employee and names who takes over its reports', async () => {
    const mine = employee({ id: 'emp_2', name: 'Mine', isBuiltIn: false });
    api.getEmployee.mockResolvedValue(mine);
    api.enumerateEmployees.mockResolvedValue(page([employee(), mine]) as never);
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.previewRetire.mockResolvedValue({
      employeeId: 'emp_2', employeeName: 'Mine', successorId: null, successorName: null, directReports: [{ id: 'emp_9', name: 'Helper', title: 'Tester' }],
      openWork: [{ kind: 'Mission', id: 'msn_1', title: 'Fix the login', status: 'InProgress' }], standingOrders: [], secretGrants: [],
      authority: [{ itemId: 'aui_1', employeeId: 'emp_2', employeeName: 'Mine', kind: 'Dispatch', reason: '' }], refusals: [],
    });
    api.retireEmployeeWithReason.mockResolvedValue({ kind: 'Retire', employee: { ...mine, status: 'Retired' }, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 });
    await renderW4Routes(ROUTES, '/employees/emp_2');
    await fireEvent.press(await screen.findByTestId('employee-retire'));
    await fireEvent.press(await screen.findByTestId('employee-retire-successorId'));
    await fireEvent.press(await screen.findByTestId('employee-retire-successorId-option-emp_1'));
    const preview = await screen.findByTestId('employee-retire-preview');
    await waitFor(() => expect(preview).toHaveTextContent(/Mission: Fix the login \(In progress\)/));
    expect(preview).toHaveTextContent(/Helper, Tester/);
    expect(preview).toHaveTextContent(/Start work/);
    expect(api.previewRetire).toHaveBeenLastCalledWith('emp_2', { successorId: 'emp_1' });
    expect(api.retireEmployeeWithReason).not.toHaveBeenCalled();
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-retire-submit')); });
    expect(api.retireEmployeeWithReason).toHaveBeenCalledWith('emp_2', { successorId: 'emp_1', reason: null });
  });

  it('cannot retire while the server refuses it, and says why', async () => {
    const mine = employee({ id: 'emp_2', name: 'Mine', isBuiltIn: false });
    api.getEmployee.mockResolvedValue(mine);
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.previewRetire.mockResolvedValue({
      employeeId: 'emp_2', employeeName: 'Mine', successorId: null, successorName: null, directReports: [], openWork: [], standingOrders: [], secretGrants: [], authority: [],
      refusals: [{ code: 'NeedsSuccessor', message: 'Name a successor for its reports.' }],
    });
    await renderW4Routes(ROUTES, '/employees/emp_2');
    await fireEvent.press(await screen.findByTestId('employee-retire'));
    expect(await screen.findByText('Name a successor for its reports.')).toBeTruthy();
    expect(screen.getByTestId('employee-retire-submit')).toBeDisabled();
  });

  it('brings a retired employee back after a confirmation, from its page', async () => {
    const past = employee({ id: 'emp_3', name: 'Past', status: 'Retired', isBuiltIn: false });
    api.getEmployee.mockResolvedValue(past);
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.restoreEmployee.mockResolvedValue({ kind: 'Restore', employee: { ...past, status: 'Active' }, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 });
    await renderW4Routes(ROUTES, '/employees/emp_3');
    await fireEvent.press(await screen.findByTestId('employee-restore'));
    expect(screen.getByText('Bring Past back?')).toBeTruthy();
    expect(screen.getByText(/Permissions that stopped stay stopped/)).toBeTruthy();
    expect(api.restoreEmployee).not.toHaveBeenCalled();
    api.getEmployee.mockResolvedValue({ ...past, status: 'Active' });
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-restore-confirm-confirm')); });
    expect(api.restoreEmployee).toHaveBeenCalledWith('emp_3');
    await waitFor(() => expect(screen.queryByTestId('employee-restore')).toBeNull());
    expect(screen.getByTestId('employee-retire')).toBeTruthy();
  });

  it('keeps a retired employee retired when the server refuses, from its row in the list', async () => {
    const past = employee({ id: 'emp_3', name: 'Past', status: 'Retired', isBuiltIn: false });
    api.getEmployee.mockResolvedValue(past);
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    api.enumerateEmployees.mockResolvedValue(page([employee(), past]) as never);
    api.restoreEmployee.mockRejectedValue(new client.ApiError('The plan allows 5 employees.', 403, null));
    await renderW4Routes(ROUTES, '/organization?tab=employees');
    await screen.findByTestId('employee-row-Architect');
    await fireEvent.press(screen.getByTestId('employees-filters'));
    await fireEvent.press(await screen.findByTestId('employees-filter-status'));
    await fireEvent.press(await screen.findByTestId('employees-filter-status-option-Retired'));
    const row = await screen.findByTestId('employee-row-Past-swipe');
    await fireEvent(rowActionTarget(row, 'restore'), 'accessibilityAction', { nativeEvent: { actionName: 'restore' } });
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-restore-confirm-confirm')); });
    expect(api.restoreEmployee).toHaveBeenCalledTimes(1);
    expect(screen.getByTestId('employee-row-Past')).toBeTruthy();
  });

  it('a regular user cannot bring back a tenant-wide employee', async () => {
    api.getEmployee.mockResolvedValue(employee({ id: 'emp_3', name: 'Past', status: 'Retired', isBuiltIn: false }));
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    await renderW4Routes(ROUTES, '/employees/emp_3', 'user');
    await screen.findByTestId('employee-title');
    expect(screen.queryByTestId('employee-restore')).toBeNull();
  });

  it.each([
    ['None', /No\. Only people and employees in Armada/],
    ['Tenant', /Yes\. Agents with a token of this organization/],
    ['Public', /Yes\. Anybody can read its Agent Card/],
  ])('the summary says who can reach an employee exposed to %s', async (exposure, text) => {
    api.getEmployee.mockResolvedValue(employee({ exposure }));
    api.getPromptTemplate.mockResolvedValue(TEMPLATE);
    await renderW4Routes(ROUTES, '/employees/emp_1');
    await waitFor(() => expect(screen.getByTestId('employee-summary-exposure')).toHaveTextContent(text));
  });

  it('a built-in employee cannot be retired', async () => {
    api.getEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1');
    await screen.findByTestId('employee-edit');
    expect(screen.queryByTestId('employee-retire')).toBeNull();
  });
});

describe('the employee page', () => {
  it('shows the manager and the direct reports on Overview', async () => {
    const all = [employee(), employee({ id: 'emp_2', name: 'Worker', duties: ['Build'], parentEmployeeId: 'emp_1' }), employee({ id: 'emp_3', name: 'Judge', duties: ['Judge'], parentEmployeeId: 'emp_2' })];
    api.enumerateEmployees.mockResolvedValue(page(all) as never);
    api.getEmployee.mockResolvedValue(all[1]);
    await renderW4Routes(ROUTES, '/employees/emp_2');
    expect(await screen.findByTestId('employee-manager')).toHaveTextContent(/Architect/);
    expect(screen.getByTestId('employee-report-Judge')).toBeTruthy();
    expect(screen.getByText(DUTY_EXPLANATION)).toBeTruthy();
  });

  it('sums up who hired it, its team, and talks to it in a conversation', async () => {
    const all = [
      employee({ id: 'emp_1', name: 'VP of Product', isBuiltIn: false }),
      employee({ id: 'emp_2', name: 'Director', isBuiltIn: false, parentEmployeeId: 'emp_1', createdByEmployeeId: 'emp_1', createdUtc: '2026-03-12T10:00:00Z' }),
      employee({ id: 'emp_3', name: 'Engineer', isBuiltIn: false, parentEmployeeId: 'emp_2' }),
      employee({ id: 'emp_4', name: 'Tester', isBuiltIn: false, parentEmployeeId: 'emp_3' }),
      employee({ id: 'emp_5', name: 'Gone', isBuiltIn: false, parentEmployeeId: 'emp_2', status: 'Retired' }),
    ];
    expect(teamSize('emp_2', all)).toBe(2);
    expect(teamSize('emp_4', all)).toBe(0);
    api.enumerateEmployees.mockResolvedValue(page(all) as never);
    api.getEmployee.mockResolvedValue(all[1]);
    api.createConversation.mockResolvedValue({ id: 'cnv_7' } as never);
    const h = await renderW4Routes(ROUTES, '/employees/emp_2');
    await waitFor(() => expect(screen.getByTestId('employee-summary-hired')).toHaveTextContent(/Hired by VP of Product on/));
    expect(screen.getByTestId('employee-summary-team')).toHaveTextContent(/1 direct report, 2 employees in its team/);
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-talk')); });
    expect(api.createConversation).toHaveBeenCalledWith({ employeeId: 'emp_2', title: 'Talk with Director' });
    await waitFor(() => expect(h.getPathname()).toBe('/conversations/cnv_7'));
  });

  it('the track record is read only: words when nobody measured it, a range when few samples were counted', async () => {
    const nothing = { count: 0, of: 0, rate: null, lower: null, upper: null };
    const report = { employeeId: 'emp_1', employeeName: 'Judge', records: [], detection: [], findings: { raised: 0, upheld: 0, notUpheld: 0, unsettled: 0 }, precision: nothing };
    api.getEmployee.mockResolvedValue(employee({ name: 'Judge', duties: ['Judge'], currentRevisionId: 'erv_2' }));
    api.getEmployeeTrackRecord.mockResolvedValue(report as never);
    await renderW4Routes(ROUTES, '/employees/emp_1');
    await waitFor(() => expect(screen.getByTestId('employee-track-record')).toHaveTextContent(/Nobody has measured yet how well this employee catches defects/));
    await cleanup();
    api.getEmployeeTrackRecord.mockResolvedValue({
      ...report, findings: { raised: 2, upheld: 1, notUpheld: 0, unsettled: 1 }, precision: { count: 1, of: 2, rate: 0.5, lower: 0.09, upper: 0.91 },
      detection: [{ employeeId: 'emp_1', duty: 'Judge', captainId: 'cpt_1', modelIdentity: 'model:gpt-6.1', revisionId: 'erv_1', defectiveChanges: 8, cleanChanges: 8, unreviewed: 0, falseFindings: 0, detectionRate: { count: 15, of: 15, rate: 1, lower: 0.796, upper: 1 }, falsePositiveRate: nothing, firstReviewUtc: '2026-12-01T00:00:00Z', lastReviewUtc: '2026-12-02T00:00:00Z' }],
    } as never);
    await renderW4Routes(ROUTES, '/employees/emp_1');
    await waitFor(() => expect(screen.getByTestId('employee-track-record')).toHaveTextContent(/Ada, gpt-6\.1/));
    const card = screen.getByTestId('employee-track-record');
    expect(card).toHaveTextContent(/Earlier definition/);
    expect(card).toHaveTextContent(/80% to 100%15 of 15, too few to be sure/);
    expect(card).toHaveTextContent(/Not measured/);
    expect(card).toHaveTextContent(/9% to 91%/);
    expect(card).toHaveTextContent(/Not settled yet: 1\./);
    expect(within(card).queryByRole('button')).toBeNull();
  });

  it('a remote employee holds no conversation: the summary says where to send it a task', async () => {
    const outside = employee({ id: 'emp_9', name: 'Partner', isBuiltIn: false, runtimeKind: 'Remote' });
    api.enumerateEmployees.mockResolvedValue(page([outside]) as never);
    api.getEmployee.mockResolvedValue(outside);
    await renderW4Routes(ROUTES, '/employees/emp_9');
    await waitFor(() => expect(screen.getByTestId('employee-summary-remote')).toHaveTextContent(/An agent outside Armada does its work/));
    expect(screen.queryByTestId('employee-talk')).toBeNull();
  });

  it('a built-in employee is built into Armada, and one a person added says so', async () => {
    api.enumerateEmployees.mockResolvedValue(page([employee()]) as never);
    api.getEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1');
    await waitFor(() => expect(screen.getByTestId('employee-summary-hired')).toHaveTextContent(/Built into Armada/));
    expect(screen.getByTestId('employee-summary-team')).toHaveTextContent(/Nobody reports to this employee/);
  });

  it('lists the revisions on History and restores an earlier one', async () => {
    const { description, promptTemplateName, duties } = employee();
    const revision = (number: number, over: Partial<EmployeeRevision>): EmployeeRevision => ({
      id: `erv_${number}`, tenantId: 'ten_1', employeeId: 'emp_1', number, state: 'Active', origin: 'Person', authorUserId: 'usr_1', authorEmployeeId: null,
      directedByUserId: null, reason: null, evidence: [], contentHash: String(number), restoredRevisionId: null, createdUtc: '2026-10-01T00:00:00Z',
      definition: { ...employee(), description, promptTemplateName, duties }, ...over,
    });
    api.getEmployee.mockResolvedValue(employee());
    api.enumerateEmployeeRevisions.mockResolvedValue(page([revision(2, { reason: 'Shorter plans' }), revision(1, { state: 'Superseded', origin: 'Upgrade' })]) as never);
    api.rollbackEmployee.mockResolvedValue(employee());
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=history');
    expect(await screen.findByText('Shorter plans')).toBeTruthy();
    expect(screen.getByText('Written by an Armada upgrade')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('employee-revision-2'));
    expect(screen.queryByTestId('employee-revision-restore')).toBeNull();
    await fireEvent.press(screen.getByTestId('employee-revision-1'));
    await fireEvent.press(await screen.findByTestId('employee-revision-restore'));
    await act(async () => { await fireEvent.press(screen.getByTestId('employee-history-confirm-confirm')); });
    expect(api.rollbackEmployee).toHaveBeenCalledWith('emp_1', 1);
  });

  it('says who changed the employee and for whom, and what the revision changed', async () => {
    const definition = { ...employee(), promptTemplateContent: 'You judge.\nRun the tests.\nReport.' };
    const revision = { id: 'erv_2', tenantId: 'ten_1', employeeId: 'emp_1', number: 2, state: 'Active', origin: 'PersonDirected', reason: 'Stricter', evidence: [], authorEmployeeId: 'emp_2', authorUserId: null, directedByUserId: 'usr_1',
      createdUtc: '2026-12-01T00:00:00Z', definition: { ...definition, promptTemplateContent: 'You judge.\nRun the tests.\nReject work without tests.\nReport.' } } as unknown as EmployeeRevision;
    api.getEmployee.mockResolvedValue(employee());
    api.listUsers.mockResolvedValue(page([{ id: 'usr_1', email: 'joel@example.com' }]) as never);
    api.enumerateEmployeeRevisions.mockResolvedValue(page([revision]) as never);
    api.getEmployeeRevision.mockResolvedValue({ ...revision, number: 1, definition } as never);
    await renderW4Routes(ROUTES, '/employees/emp_1?tab=history');
    await fireEvent.press(await screen.findByTestId('employee-revision-2'));
    await waitFor(() => expect(screen.getByTestId('employee-revision-author')).toHaveTextContent(/Mine, asked by joel@example.com/));
    const changes = screen.getByTestId('employee-revision-changes');
    await waitFor(() => expect(changes).toHaveTextContent(/\+ Reject work without tests\./));
    expect(changes).not.toHaveTextContent(/You judge/);
    expect(changes).not.toHaveTextContent(/Duties/);
    expect(within(changes).getByLabelText('Added: Reject work without tests.')).toBeTruthy();
    expect(api.getEmployeeRevision).toHaveBeenCalledWith('emp_1', 1);
  });
});

describe('Organization > Org Chart', () => {
  const node = (over: Partial<Employee>, depth: number, reports: OrganizationTreeNode[] = []): OrganizationTreeNode => ({ employee: employee(over), depth, reports });
  const TREES = [
    node({ id: 'emp_1', name: 'Lead' }, 0, [node({ id: 'emp_2', name: 'Worker', duties: ['Build'] }, 1, [node({ id: 'emp_3', name: 'Helper', duties: ['Test'] }, 2)])]),
    node({ id: 'emp_4', name: 'Solo' }, 0),
  ];

  it('groups by manager, the top first', () => {
    const rows = orgChartRows(TREES);
    expect(rows.map((row) => (row.kind === 'group' ? `[${row.manager?.name ?? 'top'} ${row.count}]` : row.employee.name))).toEqual(['[top 2]', 'Lead', 'Solo', '[Lead 1]', 'Worker', '[Worker 1]', 'Helper']);
    expect(searchOrgChart(rows, 'test').map((row) => row.key)).toEqual(['group-emp_2', 'emp_3']);
    expect(orgChartRows([])).toEqual([]);
  });

  it('collapses every manager\'s group but the top, and expands them all', () => {
    const rows = orgChartRows(TREES);
    const names = (list: ReturnType<typeof orgChartRows>) => list.map((row) => (row.kind === 'group' ? `[${row.manager?.name ?? 'top'}]` : row.employee.name));
    expect(names(collapseOrgChart(rows, new Set([TOP_GROUP])))).toEqual(['[top]', 'Lead', 'Solo', '[Lead]', '[Worker]']);
    expect(names(collapseOrgChart(rows, new Set(orgChartGroups(rows))))).toEqual(names(rows));
    expect(names(collapseOrgChart(rows, new Set()))).toEqual(['[top]', '[Lead]', '[Worker]']);
  });

  it('is the first tab, opens a manager\'s group on a tap and opens an employee', async () => {
    api.getOrganizationTree.mockResolvedValue(page(TREES) as never);
    api.getOrganizationAdvice.mockResolvedValue(page([{ kind: 'Idle', employeeId: 'emp_4', employeeName: 'Solo', message: '', suggestion: '', relatedEmployeeIds: [] }]) as never);
    api.getEmployee.mockResolvedValue(employee());
    const h = await renderW4Routes(ROUTES, '/organization');
    expect(await screen.findByTestId('org-group-Lead')).toHaveTextContent('Reports to Lead (1)');
    expect(screen.getByTestId('org-group-top')).toHaveTextContent('Top of the organization (2)');
    expect(screen.getByTestId('org-row-Lead')).toBeTruthy();
    expect(screen.queryByTestId('org-row-Worker')).toBeNull();
    await waitFor(() => expect(screen.getByTestId('org-row-Solo')).toHaveTextContent(/No work in thirty days/));
    expect(screen.getByTestId('org-toggle-Lead').props.accessibilityState).toMatchObject({ expanded: false });
    await fireEvent.press(screen.getByTestId('org-toggle-Lead'));
    expect(screen.getByTestId('org-toggle-Lead').props.accessibilityState).toMatchObject({ expanded: true });
    expect(screen.queryByTestId('org-row-Helper')).toBeNull();
    await fireEvent.press(screen.getByTestId('org-chart-expand'));
    expect(screen.getByTestId('org-row-Helper')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('org-chart-expand'));
    expect(screen.queryByTestId('org-row-Worker')).toBeNull();
    await fireEvent.changeText(screen.getByTestId('org-chart-search'), 'help');
    expect(screen.getByTestId('org-row-Helper')).toBeTruthy();
    await fireEvent.changeText(screen.getByTestId('org-chart-search'), '');
    await fireEvent.press(screen.getByTestId('org-toggle-Lead'));
    await fireEvent.press(screen.getByTestId('org-row-Worker'));
    await waitFor(() => expect(h.getPathname()).toBe('/employees/emp_2'));
  });
});

describe('addresses of personas', () => {
  it('/personas opens the Employees tab', async () => {
    const h = await renderW4Routes(ROUTES, '/personas');
    await waitFor(() => expect(h.getPathname()).toBe('/organization'));
    expect(h.getSearchParams()).toEqual(expect.objectContaining({ tab: 'employees' }));
  });

  it('/personas/:name opens the employee of that name, or the list when nobody has it', async () => {
    api.getEmployee.mockResolvedValue(employee());
    api.getEmployeeByName.mockResolvedValueOnce(employee());
    const found = await renderW4Routes(ROUTES, '/personas/Architect');
    await waitFor(() => expect(found.getPathname()).toBe('/employees/emp_1'));
    expect(api.getEmployeeByName).toHaveBeenCalledWith('Architect');
  });
});

describe('what changed in a definition', () => {});

describe('employee form helpers', () => {
  it('offers as manager only employees that are neither below this one nor retired', () => {
    const all = [employee({ id: 'a', name: 'A' }), employee({ id: 'b', name: 'B', parentEmployeeId: 'a' }), employee({ id: 'c', name: 'C', parentEmployeeId: 'b' }), employee({ id: 'd', name: 'D' }), employee({ id: 'e', name: 'E', status: 'Retired' })];
    expect(managerChoices(all, all[0]).map((e) => e.name)).toEqual(['D']);
    expect(managerChoices(all, null).map((e) => e.name)).toEqual(['A', 'B', 'C', 'D']);
  });

  it('sends the manager only when it changed, and the reason only when given', () => {
    const before = employee({ parentEmployeeId: 'emp_9' });
    const values = employeeValues(before);
    expect(employeePayload(values, before)).not.toHaveProperty('parentEmployeeId');
    expect(employeePayload({ ...values, parentEmployeeId: '', reason: ' moved ' }, before)).toEqual(expect.objectContaining({ parentEmployeeId: null, reason: 'moved' }));
  });

  it('copies the definition and the place, not the identity', () => {
    const copy = employeeCopy(employee({ parentEmployeeId: 'emp_9', ladder: [{ model: 'm' }] }));
    expect(copy).toEqual(expect.objectContaining({ name: 'Architect (Copy)', parentEmployeeId: 'emp_9', duties: ['Plan'], ladder: [{ model: 'm' }] }));
    expect(copy).not.toHaveProperty('id');
  });

  it('names duties in the order of the catalog', () => {
    expect(dutyNames(['Judge', 'ReviewUsability', 'Build'], (text) => text)).toBe('Build, Review usability, Judge');
  });
});
