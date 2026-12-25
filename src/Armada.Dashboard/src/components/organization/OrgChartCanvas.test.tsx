import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { Employee, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { enumerateEmployees, enumerateFreezes, getEmployeeRevision, getOrganizationAdvice, getOrganizationTree, listMissions, listUsers } from 'armada-ai-client';
import OrgChart from '../../pages/OrgChart';
import { translateTemplate } from '../../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    getOrganizationTree: vi.fn(), getOrganizationAdvice: vi.fn(), enumerateEmployees: vi.fn(), getEmployeeRevision: vi.fn(), enumerateFreezes: vi.fn(), listUsers: vi.fn(), listMissions: vi.fn(),
    getEmployee: vi.fn(async () => { throw new Error('unknown'); }),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => (v ?? '').slice(0, 10),
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const employee = (id: string, name: string, over: Partial<Employee> = {}): Employee => ({
  id, tenantId: 'default', name, title: null, parentEmployeeId: null, status: 'Active', duties: ['Build'], createdByEmployeeId: null, createdByUserId: null,
  createdUtc: '2026-03-12T10:00:00Z', ...over,
} as unknown as Employee);

const vp = employee('emp_vp', 'VP of Product', { title: 'VP of Product', duties: ['Manage', 'Converse'] });
const director = employee('emp_dir', 'Director', { title: 'Engineering director', parentEmployeeId: 'emp_vp', duties: ['Manage'] });
const eng = employee('emp_eng', 'Engineer', { parentEmployeeId: 'emp_dir' });
const writer = employee('emp_writer', 'Writer', { parentEmployeeId: 'emp_dir' });
const lead = employee('emp_lead', 'Lead', { parentEmployeeId: 'emp_vp', duties: ['Specify'] });
const other = employee('emp_other', 'Other');
const node = (e: Employee, reports: OrganizationTreeNode[] = []): OrganizationTreeNode => ({ employee: e, depth: 0, reports });
const wake = { employeeId: 'emp_lead', dueUtc: '2026-03-13T09:00:00Z', source: 'Schedule', standingOrderId: 'sto_1', title: 'Weekly brief', wakeId: null, frozen: false, triggers: 0, channels: 0, drafts: 0, paused: 0 } as const;
const trees = [node(vp, [node(director, [node(eng), node(writer)]), { ...node(lead), nextWake: wake }]), node(other)];

function Where() {
  const location = useLocation();
  return <p>employee page {location.pathname}</p>;
}

function renderChart() {
  return render(<MemoryRouter initialEntries={['/organization']}><Routes><Route path="/organization" element={<OrgChart />} /><Route path="/employees/:id" element={<Where />} /></Routes></MemoryRouter>);
}

const item = (name: string) => screen.getAllByRole('treeitem').find((element) => element.getAttribute('aria-labelledby') === `org-card-name-${name}`) as HTMLElement;
const card = (id: string) => item(id).querySelector(':scope > .org-card') as HTMLElement;
const names = () => screen.getAllByRole('treeitem').map((element) => element.getAttribute('data-employee-id'));

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  vi.mocked(getOrganizationTree).mockResolvedValue(page(trees));
  vi.mocked(getOrganizationAdvice).mockResolvedValue(page([{ kind: 'Idle', employeeId: 'emp_other', employeeName: 'Other', relatedEmployeeId: null, relatedEmployeeName: null, message: 'Other has had no work in thirty days.', suggestion: 'Retire it.' }]));
  vi.mocked(enumerateEmployees).mockResolvedValue(page([vp, director, eng, writer, lead, other]));
  vi.mocked(enumerateFreezes).mockResolvedValue(page([]));
  vi.mocked(listUsers).mockResolvedValue(page([]));
  vi.mocked(getEmployeeRevision).mockResolvedValue({ number: 1 } as never);
  vi.mocked(listMissions).mockResolvedValue(page([{ id: 'msn_1', employeeId: 'emp_lead', status: 'InProgress' }]));
});

afterEach(() => {
  Reflect.deleteProperty(window, 'matchMedia');
});

describe('the chart of the Org Chart', () => {
  it('is the default: a card per employee with initials, title only when it differs, duties and a status', async () => {
    renderChart();
    const tree = await screen.findByRole('tree', { name: 'Org Chart' });
    expect(tree).toHaveClass('org-tree');
    expect(screen.getByRole('button', { name: 'Chart' })).toHaveAttribute('aria-pressed', 'true');
    expect(card('emp_vp').querySelector('.org-card-avatar')).toHaveTextContent('VP');
    expect(card('emp_vp').querySelector('.org-card-title')).toBeNull();
    expect(card('emp_dir')).toHaveTextContent('Engineering director');
    expect(within(card('emp_dir')).getByText('Manage')).toBeInTheDocument();
    expect(within(card('emp_vp')).getByText('Idle')).toBeInTheDocument();
    await waitFor(() => expect(within(card('emp_lead')).getByText('Working')).toBeInTheDocument());
    expect(card('emp_lead')).toHaveTextContent('Wakes 2026-03-13T09:00:00Z, for Weekly brief');
    expect(card('emp_vp').querySelector('.org-card-wake')).toBeNull();
    await waitFor(() => expect(within(card('emp_other')).getByText('Needs attention')).toHaveAttribute('title', 'No work in thirty days: Other has had no work in thirty days.'));
    // A screen reader in the tree hears the card's status with its name, not only by reading inside the card.
    expect(item('emp_other')).toHaveAccessibleDescription(expect.stringContaining('Needs attention'));
    expect(listMissions).toHaveBeenCalledWith(expect.objectContaining({ filters: { status: 'InProgress' } }));
  });

  it('opens the top two levels, says how many are below a closed team, and remembers what was opened', async () => {
    const { unmount } = renderChart();
    await screen.findByRole('tree');
    expect(names()).toEqual(['emp_vp', 'emp_dir', 'emp_lead', 'emp_other']);
    expect(item('emp_vp')).toHaveAttribute('aria-expanded', 'true');
    expect(item('emp_dir')).toHaveAttribute('aria-expanded', 'false');
    expect(item('emp_dir')).toHaveAttribute('aria-level', '2');
    expect(item('emp_lead')).not.toHaveAttribute('aria-expanded');
    expect(item('emp_dir')).toHaveAccessibleDescription(expect.stringContaining('2 below'));
    const toggle = card('emp_dir').querySelector('.org-card-toggle') as HTMLElement;
    expect(toggle).toHaveTextContent('+2');
    fireEvent.click(toggle);
    expect(names()).toEqual(['emp_vp', 'emp_dir', 'emp_eng', 'emp_writer', 'emp_lead', 'emp_other']);
    expect(card('emp_dir').querySelector('.org-card-toggle')).toHaveTextContent('\u2212');
    expect(item('emp_dir')).toHaveFocus();
    expect(JSON.parse(localStorage.getItem('armada_org_chart_open') ?? '{}')).toEqual({ emp_dir: true });
    unmount();
    renderChart();
    await screen.findByRole('tree');
    expect(names()).toEqual(['emp_vp', 'emp_dir', 'emp_eng', 'emp_writer', 'emp_lead', 'emp_other']);
  });

  it('opens and closes everything with Expand all and Collapse all', async () => {
    renderChart();
    await screen.findByRole('tree');
    fireEvent.click(screen.getByRole('button', { name: 'Expand all' }));
    expect(names()).toHaveLength(6);
    expect(screen.getByRole('button', { name: 'Expand all' })).toBeDisabled();
    fireEvent.click(screen.getByRole('button', { name: 'Collapse all' }));
    expect(names()).toEqual(['emp_vp', 'emp_other']);
    expect(card('emp_vp').querySelector('.org-card-toggle')).toHaveTextContent('+4');
  });

  it('moves with the arrow keys as the cards stand, toggles with Space, + and -, and opens with Enter', async () => {
    renderChart();
    const tree = await screen.findByRole('tree');
    const press = (key: string) => fireEvent.keyDown(document.activeElement as HTMLElement, { key });
    item('emp_vp').focus();
    expect(item('emp_vp')).toHaveAttribute('tabindex', '0');
    press('ArrowDown');
    expect(item('emp_dir')).toHaveFocus();
    expect(item('emp_dir')).toHaveAttribute('aria-selected', 'true');
    press('ArrowRight');
    expect(item('emp_lead')).toHaveFocus();
    press('ArrowLeft');
    press(' ');
    expect(item('emp_dir')).toHaveAttribute('aria-expanded', 'true');
    press('ArrowDown');
    expect(item('emp_eng')).toHaveFocus();
    press('ArrowRight');
    expect(item('emp_writer')).toHaveFocus();
    press('ArrowUp');
    expect(item('emp_dir')).toHaveFocus();
    press('-');
    expect(item('emp_dir')).toHaveAttribute('aria-expanded', 'false');
    press('+');
    expect(item('emp_dir')).toHaveAttribute('aria-expanded', 'true');
    press('ArrowUp');
    press('ArrowRight');
    expect(item('emp_other')).toHaveFocus();
    // The chart is one Tab stop: only the chosen card's menu button follows it, the others' are reached by the arrows.
    expect(within(card('emp_other')).getByRole('button', { name: 'Actions for Other' })).toHaveAttribute('tabindex', '0');
    expect(within(card('emp_vp')).getByRole('button', { name: 'Actions for VP of Product' })).toHaveAttribute('tabindex', '-1');
    expect(screen.getByRole('region', { name: 'About Other' })).toHaveTextContent('Other has had no work in thirty days. Retire it.');
    // A key on a button inside a card (its menu) is the button's own.
    fireEvent.keyDown(within(card('emp_other')).getByRole('button', { name: 'Actions for Other' }), { key: 'ArrowLeft' });
    expect(item('emp_other')).toHaveFocus();
    expect(tree).toHaveAttribute('aria-describedby', 'org-chart-keys');
    press('Enter');
    expect(await screen.findByText('employee page /employees/emp_other')).toBeInTheDocument();
  });

  it('opens the employee when its card is clicked, but not from the toggle', async () => {
    renderChart();
    await screen.findByRole('tree');
    fireEvent.click(card('emp_dir').querySelector('.org-card-toggle') as HTMLElement);
    expect(screen.queryByText(/employee page/)).toBeNull();
    fireEvent.click(card('emp_lead'));
    expect(await screen.findByText('employee page /employees/emp_lead')).toBeInTheDocument();
  });

  it('zooms from its toolbar and keeps the zoom', async () => {
    renderChart();
    await screen.findByRole('tree');
    const tools = screen.getByRole('toolbar', { name: 'Zoom' });
    fireEvent.click(within(tools).getByRole('button', { name: 'Zoom in' }));
    expect(within(tools).getByRole('button', { name: '120% (Actual size)' })).toBeInTheDocument();
    expect(localStorage.getItem('armada_org_chart_zoom')).toBe('1.2');
    fireEvent.click(within(tools).getByRole('button', { name: 'Zoom out' }));
    fireEvent.click(within(tools).getByRole('button', { name: 'Zoom out' }));
    expect(within(tools).getByRole('button', { name: '83% (Actual size)' })).toBeInTheDocument();
    fireEvent.click(within(tools).getByRole('button', { name: '83% (Actual size)' }));
    expect(within(tools).getByRole('button', { name: '100% (Actual size)' })).toBeInTheDocument();
    expect(within(tools).getByRole('button', { name: 'Fit to window' })).toBeEnabled();
  });

  it('shows the outline on a phone, whatever was chosen, and keeps the choice for a wider window', async () => {
    Object.defineProperty(window, 'matchMedia', {
      configurable: true, writable: true,
      value: (media: string) => ({ media, matches: media === '(max-width: 768px)', addEventListener: vi.fn(), removeEventListener: vi.fn() }),
    });
    renderChart();
    const tree = await screen.findByRole('tree');
    expect(tree).toHaveClass('org-chart-tree');
    expect(screen.queryByRole('button', { name: 'Chart' })).toBeNull();
    expect(screen.getByRole('button', { name: 'Expand all' })).toBeInTheDocument();
    expect(localStorage.getItem('armada_org_chart_layout')).toBeNull();
  });
});
