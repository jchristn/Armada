import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import Captains from './Captains';
import { ApiError, createCaptain, listCaptains, listCodexModels } from '../api/client';
import { translateTemplate } from '../i18n/runtime';
import type { Captain, RuntimeLogin } from '../types/models';

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 1, objects };
}

const logins: RuntimeLogin[] = [
  { id: 'rlg_personal', name: 'Personal', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false, accountEmail: 'personal@example.com', status: 'SignedIn', active: true, createdUtc: '', lastUpdateUtc: '' },
  { id: 'rlg_work', name: 'Work', runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false, accountEmail: 'work@example.net', status: 'SignedOut', active: true, createdUtc: '', lastUpdateUtc: '' },
];

vi.mock('../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../api/client')>()),
  listCaptains: vi.fn(),
  createCaptain: vi.fn(),
  listCodexModels: vi.fn(async () => ({
    models: [{ id: 'gpt-6.3-astra', displayName: 'GPT-6.3 Astra', efforts: ['medium', 'persistent'], defaultEffort: 'medium' }],
  })),
  getUsageLatest: vi.fn(async () => page([])),
  enumerateModelEndpoints: vi.fn(async () => page([])),
  listRuntimeLogins: vi.fn(async () => page([
    ...logins,
    { ...logins[0], runtime: 'Codex', id: 'local', accountEmail: 'local@example.com' },
    { ...logins[0], runtime: 'Codex', id: 'remote', harborId: 'office', accountEmail: 'remote@example.com' },
  ])),
  listHarbors: vi.fn(async () => [{ id: 'office', name: 'Office', enabled: true, connectionStatus: 'Connected' }]),
}));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => (v ? `ago(${v})` : ''),
};
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: true, user: { id: 'usr_1' } }) }));
vi.mock('../components/shared/UserScopeFilter', () => ({ default: () => null }));

function captain(id: string, name: string, login: RuntimeLogin | null, loginId: string | null = login?.id ?? null): Captain {
  return {
    id, tenantId: 'default', name, runtime: 'ClaudeCode', model: null, state: 'Idle', allowedPersonas: null, createdUtc: '2026-10-01T00:00:00Z', lastUpdateUtc: '2026-10-01T00:00:00Z',
    loginId, login: login ? { id: login.id, name: login.name, runtime: login.runtime, harborId: null, hostName: 'Admiral', mode: login.mode, accountEmail: login.accountEmail, status: login.status, active: login.active } : null,
  } as unknown as Captain;
}

beforeEach(() => {
  vi.mocked(listCaptains).mockReset();
  vi.mocked(listCaptains).mockResolvedValue(page([
    captain('cpt_a', 'claude-a', logins[0]),
    captain('cpt_b', 'claude-b', logins[1]),
    captain('cpt_c', 'claude-c', null),
    captain('cpt_d', 'claude-d', null, 'rlg_gone'),
  ]) as never);
  vi.mocked(createCaptain).mockReset();
});

function renderPage() {
  return render(<MemoryRouter><Captains /></MemoryRouter>);
}

function row(name: string) {
  return screen.getByText(name).closest('tr')!;
}

describe('Captains login column', () => {
  it('shows the account, status and a fix link for a signed-out login, and the host default otherwise', async () => {
    renderPage();
    await screen.findByText('claude-a');
    expect(within(row('claude-a')).getByRole('link', { name: 'personal@example.com' })).toHaveAttribute('href', '/captains/logins/rlg_personal');
    expect(within(row('claude-a')).getByText('Signed in')).toBeInTheDocument();
    expect(within(row('claude-b')).getByText('Signed out')).toBeInTheDocument();
    expect(within(row('claude-b')).getByRole('link', { name: 'Fix the login' })).toHaveAttribute('href', '/captains/logins/rlg_work');
    expect(within(row('claude-c')).getByText('Host default login')).toBeInTheDocument();
    expect(within(row('claude-d')).getByText('Login missing')).toBeInTheDocument();
  });

  it('filters by login on the server', async () => {
    renderPage();
    await screen.findByText('claude-a');
    const filter = await screen.findByRole('combobox', { name: 'Login' });
    await within(filter).findByRole('option', { name: 'work@example.net (Claude Code)' });
    fireEvent.change(filter, { target: { value: 'rlg_work' } });
    await waitFor(() => expect(vi.mocked(listCaptains).mock.calls.some(([params]) => params?.filters?.loginId === 'rlg_work')).toBe(true));
  });
});

describe('Captains create form login', () => {
  it('filters the login and requests models on the selected host, including its default login', async () => {
    renderPage();
    await screen.findByText('claude-a');
    fireEvent.click(screen.getByRole('button', { name: /\+ Captain/ }));
    const dialog = screen.getByRole('heading', { name: 'Create Captain' }).closest('form')!;
    const controls = within(dialog);
    fireEvent.change(controls.getAllByRole('textbox')[0], { target: { value: 'codex-office' } });
    fireEvent.change(controls.getByDisplayValue('Select runtime...'), { target: { value: 'Codex' } });
    const host = controls.getByLabelText('Execution host');
    const login = controls.getByLabelText('Login');
    await within(login).findByText(/local@example.com/);
    expect(within(login).queryByText(/remote@example.com/)).toBeNull();
    fireEvent.change(host, { target: { value: 'office' } });
    await controls.findByText('GPT-6.3 Astra');
    expect(within(login).queryByText(/local@example.com/)).toBeNull();
    expect(within(login).getByText(/remote@example.com/)).toBeInTheDocument();
    expect(listCodexModels).toHaveBeenLastCalledWith('', 'office', expect.any(AbortSignal));
    fireEvent.change(login, { target: { value: 'remote' } });
    await controls.findByText('GPT-6.3 Astra');
    expect(listCodexModels).toHaveBeenLastCalledWith('remote', 'office', expect.any(AbortSignal));
    fireEvent.change(controls.getByLabelText('Model'), { target: { value: 'gpt-6.3-astra' } });
    fireEvent.change(controls.getByLabelText('Reasoning effort'), { target: { value: 'Persistent' } });
    fireEvent.change(host, { target: { value: '' } });
    await controls.findByText('GPT-6.3 Astra');
    expect(listCodexModels).toHaveBeenLastCalledWith('', '', expect.any(AbortSignal));
    expect(login).toHaveValue('');
    expect(controls.getByLabelText('Model')).toHaveValue('');
    expect(controls.getByLabelText('Reasoning effort')).toHaveValue('');
    expect(controls.getByText(/automatic routing/)).toBeInTheDocument();
    fireEvent.change(host, { target: { value: 'office' } });
    await controls.findByText('GPT-6.3 Astra');
    fireEvent.submit(dialog);
    await waitFor(() => expect(createCaptain).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createCaptain).mock.calls[0][0]).toMatchObject({ usageCaptureHarborId: 'office' });
    expect(vi.mocked(createCaptain).mock.calls[0][0]).not.toHaveProperty('loginId');
  });

  it('submits the selected Codex model and effort and removes them when switching runtimes', async () => {
    renderPage();
    await screen.findByText('claude-a');
    fireEvent.click(screen.getByRole('button', { name: /\+ Captain/ }));
    const dialog = screen.getByRole('heading', { name: 'Create Captain' }).closest('form')!;
    const controls = within(dialog);
    fireEvent.change(controls.getAllByRole('textbox')[0], { target: { value: 'codex-new' } });
    const runtime = controls.getByDisplayValue('Select runtime...');
    fireEvent.change(runtime, { target: { value: 'Codex' } });
    await controls.findByText('GPT-6.3 Astra');
    fireEvent.change(controls.getByLabelText('Model'), { target: { value: 'gpt-6.3-astra' } });
    fireEvent.change(controls.getByLabelText('Reasoning effort'), { target: { value: 'Persistent' } });
    fireEvent.change(runtime, { target: { value: 'ClaudeCode' } });
    expect(controls.getByLabelText('Model')).toHaveValue('');
    fireEvent.change(runtime, { target: { value: 'Codex' } });
    await controls.findByText('GPT-6.3 Astra');
    expect(controls.getByLabelText('Reasoning effort')).toHaveValue('');
    fireEvent.change(controls.getByLabelText('Model'), { target: { value: 'gpt-6.3-astra' } });
    fireEvent.change(controls.getByLabelText('Reasoning effort'), { target: { value: 'Persistent' } });
    fireEvent.submit(dialog);
    await waitFor(() => expect(createCaptain).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createCaptain).mock.calls[0][0]).toMatchObject({ model: 'gpt-6.3-astra', reasoningEffort: 'Persistent' });
  });

  it('sends the chosen login and shows a mismatch error at the field', async () => {
    vi.mocked(createCaptain).mockRejectedValueOnce(new ApiError('mismatch', 400, { code: 'RuntimeLoginMismatch', reason: 'The login is on another host.' }));
    renderPage();
    await screen.findByText('claude-a');
    fireEvent.click(screen.getByRole('button', { name: /\+ Captain/ }));
    const dialog = screen.getByRole('heading', { name: 'Create Captain' }).closest('form')!;
    fireEvent.change(within(dialog).getAllByRole('textbox')[0], { target: { value: 'claude-new' } });
    fireEvent.change(within(dialog).getByDisplayValue('Select runtime...'), { target: { value: 'ClaudeCode' } });
    const loginSelect = await within(dialog).findByLabelText('Login');
    await within(loginSelect).findByRole('option', { name: /personal@example.com/ });
    fireEvent.change(loginSelect, { target: { value: 'rlg_personal' } });
    fireEvent.submit(dialog);
    await waitFor(() => expect(createCaptain).toHaveBeenCalledTimes(1));
    expect(vi.mocked(createCaptain).mock.calls[0][0]).toMatchObject({ name: 'claude-new', runtime: 'ClaudeCode', loginId: 'rlg_personal' });
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('The login is on another host.');
  });

  it('clears the login when the runtime changes and hides it for API Endpoint captains', async () => {
    renderPage();
    await screen.findByText('claude-a');
    fireEvent.click(screen.getByRole('button', { name: /\+ Captain/ }));
    const dialog = screen.getByRole('heading', { name: 'Create Captain' }).closest('form')!;
    const runtime = within(dialog).getByDisplayValue('Select runtime...');
    fireEvent.change(runtime, { target: { value: 'ClaudeCode' } });
    const loginSelect = await within(dialog).findByLabelText('Login');
    await within(loginSelect).findByRole('option', { name: /personal@example.com/ });
    fireEvent.change(loginSelect, { target: { value: 'rlg_personal' } });
    fireEvent.change(runtime, { target: { value: 'Codex' } });
    expect(within(dialog).getByLabelText('Login')).toHaveValue('');
    fireEvent.change(runtime, { target: { value: 'ApiEndpoint' } });
    expect(within(dialog).queryByLabelText('Login')).toBeNull();
  });
});
