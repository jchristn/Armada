vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: false }) }));
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import VoyageCreate from './VoyageCreate';
import { createVoyage, listPipelines, listCaptains, listPersonas, listVessels, previewCaptainTargetSelection } from '../api/client';
import { translateTemplate } from '../i18n/runtime';
import { onlyCallArgs } from '../test/mockCalls';

vi.mock('../api/client', () => ({
  listVessels: vi.fn(),
  listPipelines: vi.fn(),
  listCaptains: vi.fn(),
  listPersonas: vi.fn(),
  createVoyage: vi.fn(),
  listRuntimeLogins: vi.fn(async () => ({ success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: 0, totalMs: 1, objects: [] })),
  listHarbors: vi.fn(async () => []),
  previewCaptainTargetSelection: vi.fn(async () => ({ missionId: '', mode: 'Enforce', strategy: 'FirstAvailable', evaluatedUtc: '', reasonCode: 'SelectedByRouting', actualCaptainId: 'cpt_1', candidates: { objects: [] } })),
  isApiStatus: () => false,
  RequestCancelledError: class extends Error {},
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../components/shared/PlaybookSelector', () => ({ default: () => null }));

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 1, objects };
}

function selectFor(label: string): HTMLSelectElement {
  const select = screen.getByText(label, { selector: 'span' }).closest('label')?.querySelector('select');
  if (!select) throw new Error(`no select for ${label}`);
  return select;
}

async function fillForm() {
  render(<MemoryRouter><VoyageCreate /></MemoryRouter>);
  await screen.findByRole('option', { name: 'gateway (vsl_1)' });
  fireEvent.change(screen.getByPlaceholderText('Name for this batch of missions'), { target: { value: 'Docs sweep' } });
  fireEvent.change(selectFor('Vessel'), { target: { value: 'vsl_1' } });
  fireEvent.change(screen.getByPlaceholderText('What needs to be done?'), { target: { value: 'Update README' } });
}

describe('VoyageCreate landing mode', () => {
  beforeEach(() => {
    vi.mocked(listVessels).mockResolvedValue(page([{ id: 'vsl_1', name: 'gateway' }]) as never);
    vi.mocked(listPipelines).mockResolvedValue(page([]) as never);
    vi.mocked(listCaptains).mockResolvedValue(page([]) as never);
    vi.mocked(listPersonas).mockResolvedValue(page([]) as never);
    vi.mocked(createVoyage).mockReset();
    vi.mocked(createVoyage).mockResolvedValue({ id: 'vyg_1' } as never);
  });

  it('has a Landing Mode select instead of the auto-push and pull request checkboxes', async () => {
    await fillForm();
    expect(screen.queryByText('Auto-Push')).toBeNull();
    expect(screen.queryByText('Auto-Create PRs')).toBeNull();
    expect(screen.queryByText('Auto-Merge PRs')).toBeNull();
    expect(screen.getByRole('checkbox', { name: 'Approve all' })).not.toBeChecked();
    const landing = selectFor('Landing Mode');
    expect(Array.from(landing.options).map((o) => o.value)).toEqual(['', 'LocalMerge', 'MergeAndPush', 'PullRequest', 'MergeQueue', 'None']);
    expect(within(landing).getByRole('option', { name: 'Default (use vessel or global setting)' })).toHaveValue('');
    expect(landing.value).toBe('');
  });

  it('sends no landingMode when inheriting', async () => {
    await fillForm();
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0]).not.toHaveProperty('landingMode');
  });

  it('sends run approval choices without changing the landing policy', async () => {
    await fillForm();
    fireEvent.click(screen.getByLabelText('Approve all'));
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0].approvalOptions).toEqual({ approveAll: true, timeoutSeconds: 600, timeoutDecision: 'Deny' });
    expect(onlyCallArgs(vi.mocked(createVoyage))[0]).not.toHaveProperty('landingMode');
  });

  it('sends the chosen landingMode', async () => {
    await fillForm();
    fireEvent.change(selectFor('Landing Mode'), { target: { value: 'MergeAndPush' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0].landingMode).toBe('MergeAndPush');
  });

  it('runs every step on the chosen captain', async () => {
    vi.mocked(listCaptains).mockResolvedValue(page([{ id: 'cpt_1', name: 'Opus', runtime: 'ClaudeCode', model: null }]) as never);
    await fillForm();
    expect(screen.getByRole('link', { name: 'Manage captains' })).toHaveAttribute('href', '/captains');
    expect(screen.getByRole('link', { name: 'Manage vessels' })).toHaveAttribute('href', '/vessels');
    const voyageModes = screen.getAllByRole('radiogroup')[0];
    fireEvent.click(within(voyageModes).getByLabelText('This captain'));
    await screen.findByRole('option', { name: 'Opus (Claude Code) - Host default login' });
    fireEvent.change(screen.getAllByLabelText('Captain', { selector: 'select' })[0], { target: { value: 'cpt_1' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0].captainAssignments).toEqual([{ persona: '*', captainId: 'cpt_1', strictCaptain: false }]);
  });

  it('runs every step on the lowest usage login of a runtime, strict by default', async () => {
    await fillForm();
    fireEvent.click(within(screen.getAllByRole('radiogroup')[0]).getByLabelText('Lowest usage of a runtime'));
    fireEvent.change(screen.getAllByLabelText('Captain runtime', { selector: 'select' })[0], { target: { value: 'ClaudeCode' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0].captainAssignments)
      .toEqual([{ persona: '*', strictCaptain: true, runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance' }]);
  });

  it('blocks submit until the chosen mode has its field', async () => {
    await fillForm();
    fireEvent.click(within(screen.getAllByRole('radiogroup')[0]).getByLabelText('Any captain on a login'));
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    expect(await screen.findAllByText('Choose a login.')).not.toHaveLength(0);
    expect(createVoyage).not.toHaveBeenCalled();
  });

  it('sends a per-mission target for a mission that chooses its own', async () => {
    await fillForm();
    fireEvent.click(screen.getByRole('button', { name: 'Choose who runs this mission' }));
    fireEvent.click(within(screen.getAllByRole('radiogroup')[1]).getByLabelText('Any captain of a runtime'));
    fireEvent.change(screen.getAllByLabelText('Captain runtime', { selector: 'select' })[0], { target: { value: 'Codex' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    const request = onlyCallArgs(vi.mocked(createVoyage))[0];
    expect(request.missions[0].captainTarget).toEqual({ kind: 'Runtime', runtime: 'Codex', strategy: 'FirstAvailable', strict: true });
    expect(request).not.toHaveProperty('captainAssignments');
    expect(previewCaptainTargetSelection).toBeDefined();
  });

  it('sends each mission\'s persona and mode', async () => {
    vi.mocked(listPersonas).mockResolvedValue(page([{ name: 'Judge' }, { name: 'Judge' }, { name: 'Worker' }]) as never);
    await fillForm();
    await screen.findByRole('option', { name: 'Judge' });
    expect(screen.getAllByRole('option', { name: 'Judge' })).toHaveLength(1);
    fireEvent.change(selectFor('Persona'), { target: { value: 'Judge' } });
    fireEvent.change(selectFor('Mode'), { target: { value: 'Audit' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0].missions[0]).toMatchObject({ persona: 'Judge', mode: 'Audit' });
  });

  it('sends no captain assignment when routing is automatic', async () => {
    await fillForm();
    fireEvent.click(screen.getByRole('button', { name: 'Create Voyage' }));
    await waitFor(() => expect(createVoyage).toHaveBeenCalledTimes(1));
    expect(onlyCallArgs(vi.mocked(createVoyage))[0]).not.toHaveProperty('captainAssignments');
  });
});
