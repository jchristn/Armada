import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { DirectoryEntry, EmployeeTemplate, EmployeeTemplateLibraryEntry } from 'armada-ai-client/types/models';
import {
  ApiError, deleteEmployeeTemplate, enumerateEmployeeTemplateLibrary, enumerateEmployeeTemplates, findEmployees, getEmployeeTemplate, hireEmployee, importEmployeeTemplate, previewHire,
} from 'armada-ai-client';
import EmployeeTemplateDetail from './EmployeeTemplateDetail';
import OrganizationHub from './OrganizationHub';
import { translateTemplate } from '../i18n/runtime';
import { dashboardBreadcrumbs } from '../lib/dashboardNavigation';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  return {
    ...actual,
    findEmployees: vi.fn(), enumerateEmployeeTemplates: vi.fn(), enumerateEmployeeTemplateLibrary: vi.fn(), importEmployeeTemplate: vi.fn(), getEmployeeTemplate: vi.fn(),
    deleteEmployeeTemplate: vi.fn(), previewHire: vi.fn(), hireEmployee: vi.fn(), enumerateEmployees: vi.fn(async () => ({ success: true, totalRecords: 0, totalMs: 1, objects: [] })),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatDate: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true, isAdmin: false, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const entry = (over: Partial<DirectoryEntry> = {}): DirectoryEntry => ({
  employeeId: 'emp_qa', name: 'Quinn', handle: 'quinn', title: 'QA engineer', description: null, duties: ['Test'], skills: ['playwright'], tags: [], shared: false, hasOffice: false,
  managerEmployeeId: 'emp_lead', managerName: 'Lead', full: true, reach: { kind: 'ThroughManager', text: 'Through Lead, your common manager.' }, ...over,
});
const template = (over: Partial<EmployeeTemplate> = {}): EmployeeTemplate => ({
  id: 'etp_qa', tenantId: 'default', name: 'qa-engineer', title: 'QA Engineer', description: 'Finds what breaks.', category: 'Engineering', duties: ['Test', 'Judge'], plannedDuties: [],
  instructions: 'Test **everything**.', promptTemplateName: null, suggestedSkills: [], suggestedEnvelope: null, suggestedRouting: [], reportsTo: 'Engineering Manager', source: 'Library',
  libraryName: 'qa-engineer', createdByUserId: 'usr_1', createdUtc: '2026-12-01T00:00:00Z', lastUpdateUtc: '2026-12-01T00:00:00Z', ...over,
});
const role = (name: string, title: string, order: number, added = false): EmployeeTemplateLibraryEntry => ({ name, title, category: null, description: null, duties: ['Build'], plannedDuties: [], reportsTo: 'CTO', order, added, markdown: null });

function Where() {
  const location = useLocation();
  return <output data-testid="where">{location.pathname}{location.search}</output>;
}

function renderAt(address: string) {
  return render(
    <MemoryRouter initialEntries={[address]}>
      <Routes>
        <Route path="/organization" element={<OrganizationHub />} />
        <Route path="/employee-templates/:id" element={<EmployeeTemplateDetail />} />
      </Routes>
      <Where />
    </MemoryRouter>,
  );
}

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  vi.mocked(findEmployees).mockResolvedValue(page([entry()]));
  vi.mocked(enumerateEmployeeTemplates).mockResolvedValue(page([template({ id: 'etp_worker', name: 'worker', title: 'Worker', source: 'BuiltIn' }), template()]));
  vi.mocked(enumerateEmployeeTemplateLibrary).mockResolvedValue(page([role('cto', 'CTO', 2, true), role('devops', 'DevOps Engineer', 9)]));
  vi.mocked(getEmployeeTemplate).mockResolvedValue(template());
});

describe('Directory', () => {
  it('searches by words, duty, skill and tag, and says how each match is reached', async () => {
    renderAt('/organization?tab=directory');
    const table = await screen.findByRole('table', { name: 'Directory' });
    expect(await within(table).findByRole('link', { name: 'Quinn' })).toHaveAttribute('href', '/employees/emp_qa');
    expect(table).toHaveTextContent('Through Lead, your common manager.');
    const form = screen.getByRole('search', { name: 'Search the directory' });
    fireEvent.change(within(form).getByRole('searchbox', { name: 'Words' }), { target: { value: ' flaky tests ' } });
    fireEvent.change(within(form).getByRole('combobox', { name: 'Duty' }), { target: { value: 'Test' } });
    fireEvent.change(within(form).getByRole('textbox', { name: 'Skill' }), { target: { value: 'playwright' } });
    fireEvent.click(within(form).getByRole('button', { name: 'Search' }));
    await waitFor(() => expect(vi.mocked(findEmployees).mock.lastCall?.[0]).toMatchObject({ text: 'flaky tests', duty: 'Test', skill: 'playwright', tag: null, skip: 0 }));
  });

  it('has no column for the way to an employee when the search has no starting place', async () => {
    vi.mocked(findEmployees).mockResolvedValue(page([entry({ reach: undefined })]));
    renderAt('/organization?tab=directory');
    const table = await screen.findByRole('table', { name: 'Directory' });
    expect(await within(table).findByRole('link', { name: 'Quinn' })).toBeInTheDocument();
    expect(within(table).queryByRole('columnheader', { name: 'How to reach it' })).toBeNull();
  });

  it('is a tab of Organization with a trail', () => {
    expect(dashboardBreadcrumbs('/organization', '?tab=directory').map((item) => item.label)).toEqual(['Dashboard', 'Organization', 'Directory']);
    expect(dashboardBreadcrumbs('/employee-templates/etp_qa').map((item) => item.label)).toEqual(['Dashboard', 'Organization', 'Templates', 'etp_qa']);
  });
});

describe('Templates', () => {
  it('lists the templates and adds a role from the library', async () => {
    vi.mocked(importEmployeeTemplate).mockResolvedValue(template({ id: 'etp_devops', title: 'DevOps Engineer' }));
    renderAt('/organization?tab=templates');
    const table = await screen.findByRole('table', { name: 'Templates' });
    expect(await within(table).findByRole('link', { name: 'QA Engineer' })).toHaveAttribute('href', '/employee-templates/etp_qa');
    expect(table).toHaveTextContent('Built in');
    fireEvent.click(screen.getByRole('button', { name: 'Add from library' }));
    const dialog = await screen.findByRole('dialog', { name: 'Add from library' });
    const library = await within(dialog).findByRole('table', { name: 'Library' });
    expect(within(library).getAllByRole('row')[1]).toHaveTextContent('Added');
    fireEvent.click(within(library).getByRole('button', { name: 'Add DevOps Engineer' }));
    await waitFor(() => expect(importEmployeeTemplate).toHaveBeenCalledWith({ libraryName: 'devops' }));
    expect(pushToast).toHaveBeenCalledWith('success', 'Template "DevOps Engineer" added.');
  });

  it('imports a role file', async () => {
    vi.mocked(importEmployeeTemplate).mockResolvedValue(template({ id: 'etp_own', title: 'Own role' }));
    renderAt('/organization?tab=templates');
    fireEvent.click(await screen.findByRole('button', { name: 'Import a role file' }));
    const dialog = await screen.findByRole('dialog', { name: 'Import a role file' });
    const save = within(dialog).getByRole('button', { name: 'Import' });
    expect(save).toBeDisabled();
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Or paste it' }), { target: { value: '---\ntitle: Own role\n---\nDo it.' } });
    fireEvent.click(save);
    await waitFor(() => expect(importEmployeeTemplate).toHaveBeenCalledWith({ markdown: '---\ntitle: Own role\n---\nDo it.', name: null }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  });

  it('opens a template with its instructions, and removes one that is not built in', async () => {
    vi.mocked(deleteEmployeeTemplate).mockResolvedValue(template());
    renderAt('/employee-templates/etp_qa');
    expect(await screen.findByRole('heading', { name: 'QA Engineer' })).toBeInTheDocument();
    expect(screen.getByText('everything')).toBeInTheDocument();
    expect(screen.getByText('Engineering Manager')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Remove' }));
    fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Remove' }));
    await waitFor(() => expect(deleteEmployeeTemplate).toHaveBeenCalledWith('etp_qa'));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/organization?tab=templates'));
  });

  it('hires from a template, and opens the new employee', async () => {
    vi.mocked(previewHire).mockResolvedValue({ outcome: 'Hired', message: null, authority: [], guards: [], employee: {} } as never);
    vi.mocked(hireEmployee).mockResolvedValue({ outcome: 'Hired', employee: { id: 'emp_new', name: 'QA Engineer' }, message: '' } as never);
    renderAt('/organization?tab=templates');
    fireEvent.click(await screen.findByRole('button', { name: 'Hire QA Engineer' }));
    const dialog = await screen.findByRole('dialog', { name: 'Hire an employee' });
    expect(within(dialog).getByRole('textbox', { name: 'Name' })).toHaveValue('QA Engineer');
    expect(await within(dialog).findByText('It would be hired at once.')).toBeInTheDocument();
    fireEvent.click(within(dialog).getByRole('button', { name: 'Hire' }));
    await waitFor(() => expect(hireEmployee).toHaveBeenCalledWith(expect.objectContaining({ name: 'QA Engineer', templateId: 'etp_qa', duties: null })));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/employees/emp_new'));
  });

  it('a built-in template cannot be removed, and a missing one has a way back', async () => {
    vi.mocked(getEmployeeTemplate).mockResolvedValueOnce(template({ source: 'BuiltIn' }));
    const { unmount } = renderAt('/employee-templates/etp_qa');
    await screen.findByRole('heading', { name: 'QA Engineer' });
    expect(screen.queryByRole('button', { name: 'Remove' })).toBeNull();
    unmount();
    vi.mocked(getEmployeeTemplate).mockRejectedValueOnce(new ApiError('Gone', 404, null));
    renderAt('/employee-templates/etp_gone');
    expect(await screen.findByText('Template not found.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open Templates' })).toHaveAttribute('href', '/organization?tab=templates');
  });
});
