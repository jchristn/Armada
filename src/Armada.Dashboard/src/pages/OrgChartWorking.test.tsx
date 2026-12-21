import { createEvent, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Employee, MovePreview, OrganizationTreeNode } from 'armada-ai-client/types/models';
import {
  applyManifest, enumerateEmployees, enumerateFreezes, exportManifest, hireEmployee, previewHire, previewRetire, retireEmployeeWithReason, getEmployeeRevision, getOrganizationAdvice, getOrganizationTree, listUsers, moveEmployee, previewManifest, previewMove,
} from 'armada-ai-client';
import OrgChart from './OrgChart';
import { translateTemplate } from '../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    getOrganizationTree: vi.fn(), getOrganizationAdvice: vi.fn(), enumerateEmployees: vi.fn(), previewMove: vi.fn(), moveEmployee: vi.fn(), getEmployeeRevision: vi.fn(),
    enumerateFreezes: vi.fn(), previewRetire: vi.fn(), retireEmployeeWithReason: vi.fn(), previewHire: vi.fn(), hireEmployee: vi.fn(), enumerateEmployeeTemplates: vi.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] })),
    listUsers: vi.fn(), exportManifest: vi.fn(), previewManifest: vi.fn(), applyManifest: vi.fn(), getEmployee: vi.fn(async () => { throw new Error('unknown'); }),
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
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const employee = (id: string, name: string, over: Partial<Employee> = {}): Employee => ({
  id, tenantId: 'default', name, title: null, parentEmployeeId: null, status: 'Active', duties: ['Build'], createdByEmployeeId: null, createdByUserId: null,
  createdUtc: '2026-03-12T10:00:00Z', ...over,
} as unknown as Employee);

const vp = employee('emp_vp', 'VP of Product', { createdByUserId: 'usr_joel' });
const director = employee('emp_dir', 'Director', { parentEmployeeId: 'emp_vp', createdByEmployeeId: 'emp_vp' });
const eng = employee('emp_eng', 'Engineer', { parentEmployeeId: 'emp_dir', createdByEmployeeId: 'emp_dir' });
const other = employee('emp_other', 'Other');
const node = (e: Employee, reports: OrganizationTreeNode[] = []): OrganizationTreeNode => ({ employee: e, depth: 0, reports });
const trees = [node(vp, [node(director, [node(eng)])]), node(other)];

const preview = (over: Partial<MovePreview> = {}): MovePreview => ({
  employeeId: 'emp_eng', employeeName: 'Engineer', fromManagerId: 'emp_dir', fromManagerName: 'Director', toManagerId: 'emp_other', toManagerName: 'Other', moving: 1,
  authorityLost: [{ itemId: 'aui_1', employeeId: 'emp_eng', employeeName: 'Engineer', kind: 'Dispatch', reason: 'Other cannot pass it on' }], refusals: [], ...over,
});

function renderChart() {
  return render(<MemoryRouter initialEntries={['/organization']}><Routes><Route path="/organization" element={<OrgChart />} /><Route path="/employees/:id" element={<p>employee page</p>} /></Routes></MemoryRouter>);
}

beforeEach(() => {
  localStorage.clear();
  // Most of these use the outline with every team open; the chart is the default and opens only the top two levels.
  localStorage.setItem('armada_org_chart_layout', 'outline');
  localStorage.setItem('armada_org_chart_open', JSON.stringify({ emp_dir: true }));
  vi.clearAllMocks();
  vi.mocked(getOrganizationTree).mockResolvedValue(page(trees));
  vi.mocked(getOrganizationAdvice).mockResolvedValue(page([{ kind: 'Idle', employeeId: 'emp_other', employeeName: 'Other', relatedEmployeeId: null, relatedEmployeeName: null, message: 'Other has had no work in thirty days.', suggestion: 'Retire it.' }]));
  vi.mocked(enumerateEmployees).mockResolvedValue(page([vp, director, eng, other]));
  vi.mocked(enumerateFreezes).mockResolvedValue(page([]));
  vi.mocked(listUsers).mockResolvedValue(page([{ id: 'usr_joel', firstName: 'Joel', lastName: '', email: 'j@example.com' }]));
  vi.mocked(getEmployeeRevision).mockResolvedValue({ number: 1, directedByUserId: 'usr_joel' } as never);
  vi.mocked(previewMove).mockResolvedValue(preview());
  vi.mocked(moveEmployee).mockResolvedValue({ kind: 'Move', employee: eng, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 } as never);
});

describe('Org Chart as the working view', () => {
  it('shows health, advice and where each employee came from, also to a screen reader', async () => {
    renderChart();
    const rows = await screen.findAllByRole('treeitem');
    expect(within(rows[3]).getByText('No work in thirty days')).toHaveAttribute('title', 'Other has had no work in thirty days. Retire it.');
    expect(within(rows[3]).getByRole('img', { name: 'Needs attention' })).toBeInTheDocument();
    expect(within(rows[0]).getByRole('img', { name: 'Healthy' })).toBeInTheDocument();
    await waitFor(() => expect(rows[0]).toHaveAttribute('title', 'Created by Joel on 2026-03-12'));
    expect(rows[1]).toHaveAccessibleDescription('Hired by VP of Product on 2026-03-12');
    fireEvent.focus(rows[1]);
    await waitFor(() => expect(rows[1]).toHaveAccessibleDescription('Hired by VP of Product on 2026-03-12, directed by Joel'));
    expect(getEmployeeRevision).toHaveBeenCalledWith('emp_dir', 1);
  });

  it('moves an employee by keyboard, after showing the authority it would lose', async () => {
    renderChart();
    const tree = await screen.findByRole('tree');
    fireEvent.keyDown(tree, { key: 'End' });
    fireEvent.keyDown(tree, { key: 'ArrowUp' });
    expect(screen.getAllByRole('treeitem')[2]).toHaveFocus();
    fireEvent.keyDown(tree, { key: 'm' });
    const dialog = await screen.findByRole('dialog', { name: 'Move Engineer' });
    const move = within(dialog).getByRole('button', { name: 'Move' });
    expect(move).toBeDisabled();
    const manager = within(dialog).getByRole('combobox', { name: 'New manager' });
    expect(within(manager).queryByRole('option', { name: 'Director' })).toBeNull();
    fireEvent.change(manager, { target: { value: 'emp_other' } });
    expect(await within(dialog).findByText('Engineer loses Start work: Other cannot pass it on')).toBeInTheDocument();
    expect(previewMove).toHaveBeenCalledWith('emp_eng', { managerId: 'emp_other' });
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Reason (optional)' }), { target: { value: 'New team' } });
    fireEvent.click(move);
    await waitFor(() => expect(moveEmployee).toHaveBeenCalledWith('emp_eng', { managerId: 'emp_other', reason: 'New team' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
    expect(pushToast).toHaveBeenCalledWith('success', 'Engineer moved.');
  });

  it('keeps Move off while the move is refused', async () => {
    vi.mocked(previewMove).mockResolvedValue(preview({ refusals: [{ code: 'GuardTripped', message: 'Other already has 12 direct reports.' }] }));
    renderChart();
    fireEvent.click(await screen.findByRole('button', { name: 'Move to... VP of Product' }));
    const dialog = await screen.findByRole('dialog', { name: 'Move VP of Product' });
    fireEvent.change(within(dialog).getByRole('combobox', { name: 'New manager' }), { target: { value: 'emp_other' } });
    expect(await within(dialog).findByText('Other already has 12 direct reports.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Move' })).toBeDisabled();
  });

  it('in the chart, dropping a box on another opens Move To with that manager', async () => {
    renderChart();
    await screen.findByRole('tree');
    fireEvent.click(screen.getByRole('button', { name: 'Chart' }));
    expect(screen.getByRole('tree')).toHaveClass('org-tree');
    const box = (name: string) => screen.getByRole('link', { name }).closest('.org-card') as HTMLElement;
    const data = { setData: vi.fn(), effectAllowed: '', dropEffect: '' };
    fireEvent.dragStart(box('Engineer'), { dataTransfer: data });
    const overDirector = createEvent.dragOver(box('Director'), { dataTransfer: data });
    fireEvent(box('Director'), overDirector);
    expect(overDirector.defaultPrevented).toBe(false);
    fireEvent.dragOver(box('Other'), { dataTransfer: data });
    expect(box('Other')).toHaveClass('is-drop-target');
    fireEvent.drop(box('Other'), { dataTransfer: data });
    const dialog = await screen.findByRole('dialog', { name: 'Move Engineer' });
    expect(within(dialog).getByRole('combobox', { name: 'New manager' })).toHaveValue('emp_other');
    await waitFor(() => expect(previewMove).toHaveBeenCalledWith('emp_eng', { managerId: 'emp_other' }));
    expect(localStorage.getItem('armada_org_chart_layout')).toBe('chart');
  });
});

describe('Org Chart: freezes, retiring and hiring', () => {
  it('marks everyone a team freeze holds, and gives the reason for the one chosen', async () => {
    vi.mocked(enumerateFreezes).mockResolvedValue(page([{ id: 'frz_1', scope: 'Subtree', scopeId: 'emp_dir', state: 'Active', reason: 'Incident review' }]));
    renderChart();
    await waitFor(() => expect(screen.getAllByText('Frozen')).toHaveLength(2));
    const rows = screen.getAllByRole('treeitem');
    expect(rows[0]).not.toHaveTextContent('Frozen');
    expect(rows[2]).toHaveTextContent('Frozen');
    fireEvent.focus(rows[2]);
    expect(screen.getByRole('region', { name: 'About Engineer' })).toHaveTextContent('Frozen: Incident review');
  });

  it('says what the advice about the chosen employee means, and retires it with a preview', async () => {
    vi.mocked(previewRetire).mockResolvedValue({ employeeId: 'emp_other', employeeName: 'Other', successorId: null, successorName: null, directReports: [], openWork: [], standingOrders: [], secretGrants: [], authority: [], refusals: [] });
    vi.mocked(retireEmployeeWithReason).mockResolvedValue({ kind: 'Retire', employee: other, authorityRevoked: [], reportsMoved: [], inboxItemsClosed: 0 } as never);
    renderChart();
    fireEvent.focus((await screen.findAllByRole('treeitem'))[3]);
    const about = screen.getByRole('region', { name: 'About Other' });
    await waitFor(() => expect(about).toHaveTextContent('Other has had no work in thirty days. Retire it.'));
    fireEvent.click(within(about).getByRole('button', { name: 'Retire Other' }));
    const dialog = await screen.findByRole('dialog', { name: 'Retire Other' });
    expect(await within(dialog).findByText('It has no direct reports.')).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Retire' }));
    await waitFor(() => expect(retireEmployeeWithReason).toHaveBeenCalledWith('emp_other', { successorId: null, reason: null }));
    expect(pushToast).toHaveBeenCalledWith('warning', 'Other is retired.');
  });

  it('from the menu of a box, hires under that employee after saying what the hire would do', async () => {
    vi.mocked(previewHire).mockResolvedValue({
      outcome: 'Requested', message: 'The team is at its limit.', employee: eng, guards: [],
      authority: [{ asked: { kind: 'Dispatch' }, granted: null, cut: false, why: 'Its manager does not hold it' }],
    } as never);
    vi.mocked(hireEmployee).mockResolvedValue({ outcome: 'Requested', employee: null, message: '' } as never);
    renderChart();
    await screen.findByRole('tree');
    fireEvent.click(screen.getByRole('button', { name: 'Chart' }));
    fireEvent.click(screen.getByRole('button', { name: 'Actions for Director' }));
    expect(screen.getAllByRole('menuitem').map((item) => item.textContent)).toEqual(['Move to...', 'Hire under it', 'Retire']);
    fireEvent.click(screen.getByRole('menuitem', { name: 'Hire under it' }));
    const dialog = await screen.findByRole('dialog', { name: 'Hire an employee' });
    await waitFor(() => expect(within(dialog).getByRole('combobox', { name: 'Reports to' })).toHaveValue('emp_dir'));
    expect(within(dialog).getByRole('button', { name: 'Hire' })).toBeDisabled();
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Name' }), { target: { value: 'Ada' } });
    fireEvent.click(within(dialog).getByRole('checkbox', { name: 'Build' }));
    expect(await within(dialog).findByText('It goes to Needs You as a hire request, for a person to approve.')).toBeInTheDocument();
    expect(dialog).toHaveTextContent('Start work: not given. Its manager does not hold it');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Send the request' }));
    await waitFor(() => expect(hireEmployee).toHaveBeenCalledWith(expect.objectContaining({ name: 'Ada', duties: ['Build'], parentEmployeeId: 'emp_dir', templateId: null })));
    expect(pushToast).toHaveBeenCalledWith('info', 'The hire waits in Needs You for a person to approve it.');
  });

  it('does not hire what the server refuses', async () => {
    vi.mocked(previewHire).mockResolvedValue({ outcome: 'Refused', message: 'The name is taken.', employee: eng, guards: [], authority: [] } as never);
    renderChart();
    fireEvent.click(await screen.findByRole('button', { name: 'Hire' }));
    const dialog = await screen.findByRole('dialog', { name: 'Hire an employee' });
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Name' }), { target: { value: 'Other' } });
    fireEvent.click(within(dialog).getByRole('checkbox', { name: 'Build' }));
    expect(await within(dialog).findByText('The name is taken.')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Hire' })).toBeDisabled();
  });
});

describe('Manifests', () => {
  it('exports the organization as text to copy or download', async () => {
    vi.mocked(exportManifest).mockResolvedValue({ apiVersion: 'armada/v1', text: 'apiVersion: armada/v1\nemployees: []\n', employeeCount: 4, notes: ['Secrets are never exported.'] });
    renderChart();
    fireEvent.click(await screen.findByRole('button', { name: 'Export' }));
    const dialog = await screen.findByRole('dialog', { name: 'Export the organization' });
    expect(await within(dialog).findByText(/employees: \[\]/)).toBeInTheDocument();
    expect(dialog).toHaveTextContent('4 employees');
    expect(dialog).toHaveTextContent('Secrets are never exported.');
  });

  it('applies only a manifest whose dry run passed, and names the line of each error', async () => {
    vi.mocked(previewManifest)
      .mockResolvedValueOnce({ valid: false, apiVersion: null, name: null, errors: [{ line: 3, column: 1, path: 'employees[0]', message: 'name is required' }], steps: [], checklist: [], widensAuthority: false })
      .mockResolvedValueOnce({
        valid: true, apiVersion: 'armada/v1', name: 'acme', errors: [], widensAuthority: false,
        steps: [{ order: 1, kind: 'Create', employeeName: 'Ada', employeeId: null, line: 4, changes: [{ field: 'title', before: null, after: 'Engineer' }], outcome: 'Planned', message: null, inverse: null }],
        checklist: [{ order: 1, kind: 'Captain', text: 'Ada needs a captain.', employees: ['Ada'], command: null }],
      });
    vi.mocked(applyManifest).mockResolvedValue({ id: 'mfa_1', status: 'Applied', steps: [], checklist: [] } as never);
    renderChart();
    fireEvent.click(await screen.findByRole('button', { name: 'Apply a manifest' }));
    const dialog = await screen.findByRole('dialog', { name: 'Apply a manifest' });
    const text = within(dialog).getByRole('textbox', { name: 'Manifest' });
    fireEvent.change(text, { target: { value: 'apiVersion: armada/v1' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Preview' }));
    expect(await within(dialog).findByText('Line 3: name is required')).toBeInTheDocument();
    expect(within(dialog).getByRole('button', { name: 'Apply' })).toBeDisabled();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Preview' }));
    const steps = await within(dialog).findByRole('list', { name: 'What would change' });
    expect(steps).toHaveTextContent('Create Ada line 4');
    expect(steps).toHaveTextContent('Engineer');
    expect(dialog).toHaveTextContent('Ada needs a captain.');
    fireEvent.change(text, { target: { value: 'apiVersion: armada/v1\n# edited' } });
    expect(within(dialog).getByRole('button', { name: 'Apply' })).toBeDisabled();
    fireEvent.change(text, { target: { value: 'apiVersion: armada/v1' } });
    vi.mocked(previewManifest).mockResolvedValue({ valid: true, apiVersion: 'armada/v1', name: null, errors: [], steps: [], checklist: [], widensAuthority: true });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Preview' }));
    expect(await within(dialog).findByText(/gives more authority than exists now/)).toBeInTheDocument();
    await waitFor(() => expect(within(dialog).getByRole('button', { name: 'Apply' })).toBeEnabled());
    fireEvent.click(within(dialog).getByRole('button', { name: 'Apply' }));
    await waitFor(() => expect(applyManifest).toHaveBeenCalledWith({ manifest: 'apiVersion: armada/v1', reason: null, grantAuthority: false }));
    expect(await within(dialog).findByText('Applied: every step applied.')).toBeInTheDocument();
  });
});
