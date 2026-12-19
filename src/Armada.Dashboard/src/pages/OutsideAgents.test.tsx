import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { A2APeer, A2AStreamUpdate, DirectoryEntry, Employee, RemoteAgent, RemoteEmployee } from 'armada-ai-client/types/models';
import {
  acceptAgentCard, addRemoteEmployee, ApiError, enumerateAgentTasks, enumerateAuthority, enumerateEmployees, enumeratePeers, findEmployees, getEmployeeMcpTool, getOutboundAllowedNetworks, getPeer, getRemoteEmployee, getSettings,
  listA2ASigningKeys, offerEmployeeMcpTool, refreshRemoteAgentCard, registerPeer, removePeer, rotateA2ASigningKey, setEmployeeExposure, setOutboundAllowedNetworks, streamA2AMessage, updatePeer,
} from 'armada-ai-client';
import EmployeeToolSection from '../components/a2a/EmployeeToolSection';
import ExposurePanel from '../components/a2a/ExposurePanel';
import RemoteAgentPanel from '../components/a2a/RemoteAgentPanel';
import TryItPanel from '../components/a2a/TryItPanel';
import { translateTemplate } from '../i18n/runtime';
import { dashboardBreadcrumbs } from '../lib/dashboardNavigation';
import A2ASettings from './A2ASettings';
import OrganizationHub from './OrganizationHub';
import PeerDetail from './PeerDetail';

vi.mock('armada-ai-client', async (importOriginal) => {
  const actual = await importOriginal<typeof import('armada-ai-client')>();
  const none = { success: true, totalRecords: 0, totalMs: 1, objects: [] };
  return {
    ...actual,
    acceptAgentCard: vi.fn(), addRemoteEmployee: vi.fn(), enumerateAgentTasks: vi.fn(), enumerateAuthority: vi.fn(async () => none), getAgentCard: vi.fn(async () => ({ card: { supportedInterfaces: [{ url: 'https://proxy.example/instances/home/a2a/default/quinn' }] } })), enumerateEmployees: vi.fn(), enumeratePeers: vi.fn(), findEmployees: vi.fn(), getEmployeeMcpTool: vi.fn(), getOutboundAllowedNetworks: vi.fn(),
    getPeer: vi.fn(), getRemoteEmployee: vi.fn(), getSettings: vi.fn(), listA2ASigningKeys: vi.fn(), offerEmployeeMcpTool: vi.fn(), refreshRemoteAgentCard: vi.fn(), registerPeer: vi.fn(), removePeer: vi.fn(),
    rotateA2ASigningKey: vi.fn(), setEmployeeExposure: vi.fn(), setOutboundAllowedNetworks: vi.fn(), streamA2AMessage: vi.fn(), updatePeer: vi.fn(),
    listVessels: vi.fn(async () => ({ ...none, totalRecords: 1, objects: [{ id: 'vsl_1', name: 'storefront' }] })), enumerateSecrets: vi.fn(async () => none), listUsers: vi.fn(async () => none),
  };
});

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '', formatDate: (v: string | null | undefined) => v ?? '', formatRelativeTime: (v: string | null | undefined) => v ?? '',
};
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
const pushToast = vi.fn();
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast }) }));
const auth = { isTenantAdmin: true, isAdmin: true, user: { user: { id: 'usr_1', tenantId: 'default' } } };
vi.mock('../context/AuthContext', () => ({ useAuth: () => auth }));
vi.mock('../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));

const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const employee = (over: Partial<Employee> = {}) => ({
  id: 'emp_qa', tenantId: 'default', handle: 'quinn', name: 'Quinn', title: 'QA engineer', duties: ['Test'], hasOffice: false, status: 'Active', exposure: 'None', runtimeKind: 'Captain', tags: [], skills: [], ...over,
}) as unknown as Employee;
const peer = (over: Partial<A2APeer> = {}): A2APeer => ({
  id: 'apr_1', tenantId: 'default', name: 'Partner Admiral', description: 'The design agency', state: 'Active', employees: ['emp_qa'], duties: [], tasksPerHour: 60, tasksAtOnce: 5, tasksPerDay: 500,
  credentialPreview: 'armada_peer_ab...', secretId: 'sec_1', createdByUserId: 'usr_1', lastSeenUtc: null, createdUtc: '2026-12-01', lastUpdateUtc: '2026-12-01', ...over,
});
const card = (over: object = {}) => JSON.stringify({ name: 'Harbor Reviewer', version: '1', supportedInterfaces: [{ url: 'https://agent.example/a2a' }], skills: [{ id: 'a', name: 'Review' }], ...over });
const remote = (over: Partial<RemoteAgent> = {}, pendingCardHash: string | null = null): RemoteEmployee => ({
  employee: employee({ id: 'emp_remote', name: 'Harbor Reviewer', runtimeKind: 'Remote', duties: ['Judge'] }),
  agent: { employeeId: 'emp_remote', protocol: 'A2A', endpoint: 'https://agent.example', state: 'Available', cardJson: card(), cardSigned: true, cardVerified: true, pendingCardJson: null, pendingCardVerified: false, lastError: null, ...over } as RemoteAgent,
  cardChanges: [],
  pendingCardHash,
});

const Where = () => { const location = useLocation(); return <output data-testid="where">{location.pathname}{location.search}</output>; };
function renderAt(address: string) {
  return render(
    <MemoryRouter initialEntries={[address]}>
      <Routes>
        <Route path="/organization" element={<OrganizationHub />} />
        <Route path="/peers/:id" element={<PeerDetail />} />
        <Route path="/server" element={<A2ASettings />} />
      </Routes>
      <Where />
    </MemoryRouter>,
  );
}

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  Object.assign(auth, { isTenantAdmin: true, isAdmin: true });
  vi.mocked(enumerateEmployees).mockResolvedValue(page([employee({ exposure: 'Tenant' }), employee({ id: 'emp_hidden', name: 'Hidden One', duties: ['Judge'] }), remote().employee]));
  vi.mocked(enumeratePeers).mockResolvedValue(page([peer()]));
  vi.mocked(enumerateAgentTasks).mockResolvedValue(page([{ id: 'tsk_9', contextId: 'ctx_1' }]));
  vi.mocked(getRemoteEmployee).mockResolvedValue(remote());
  vi.mocked(getPeer).mockResolvedValue(peer());
});

describe('exposure', () => {
  const show = (over: Partial<Employee> = {}, canChange = true, onChanged = vi.fn()) => { render(<MemoryRouter><ExposurePanel employee={employee(over)} canChange={canChange} onChanged={onChanged} /></MemoryRouter>); return onChanged; };

  it('says who could reach it before anything changes, and makes a card public only after a tick', async () => {
    vi.mocked(setEmployeeExposure).mockResolvedValue(employee({ exposure: 'Public' }));
    const changed = show();
    expect(await screen.findByText(/Nobody outside Armada can find Quinn/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Change exposure' }));
    const dialog = await screen.findByRole('dialog', { name: 'Who can reach Quinn from outside?' });
    expect(within(dialog).getByRole('button', { name: 'Choose another exposure' })).toBeDisabled();
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Public card' }));
    expect(await within(dialog).findByText(/Anybody who has the address can read the card of Quinn/)).toBeInTheDocument();
    expect(within(dialog).getByText('This peer can send it tasks too: Partner Admiral.')).toBeInTheDocument();
    expect(within(dialog).getByText(/People and tokens of your tenant can start missions on the vessels they may use, with these duties: Test/)).toBeInTheDocument();
    const save = within(dialog).getByRole('button', { name: 'Make its card public' });
    expect(save).toBeDisabled();
    fireEvent.click(within(dialog).getByRole('checkbox', { name: /I want anybody/ }));
    expect(setEmployeeExposure).not.toHaveBeenCalled();
    fireEvent.click(save);
    await waitFor(() => expect(setEmployeeExposure).toHaveBeenCalledWith('emp_qa', 'Public'));
    await waitFor(() => expect(changed).toHaveBeenCalled());
  });

  it('names what a caller can have it do without a person, and the address its card names', async () => {
    vi.mocked(enumerateAuthority).mockResolvedValueOnce(page([{ kind: 'Dispatch', state: 'Active' }]));
    render(<MemoryRouter><ExposurePanel employee={employee({ exposure: 'Tenant' })} canChange address="https://proxy.example/instances/home/a2a/default/quinn" /></MemoryRouter>);
    expect(await screen.findByText('It may do this alone, so it may also do it because they ask: Start work.')).toBeInTheDocument();
    expect(screen.getByText('https://proxy.example/instances/home/a2a/default/quinn/.well-known/agent-card.json')).toBeInTheDocument();
  });

  it('forgets the tick when another exposure is looked at in between', async () => {
    show();
    fireEvent.click(screen.getByRole('button', { name: 'Change exposure' }));
    const dialog = await screen.findByRole('dialog');
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Public card' }));
    fireEvent.click(within(dialog).getByRole('checkbox'));
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Your tenant and its peers' }));
    expect(within(dialog).queryByRole('checkbox')).toBeNull();
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Public card' }));
    expect(within(dialog).getByRole('checkbox')).not.toBeChecked();
  });

  it('keeps the dialog and says why when the server refuses', async () => {
    vi.mocked(setEmployeeExposure).mockRejectedValue(new ApiError('You may not expose this employee.', 403, null));
    show();
    fireEvent.click(screen.getByRole('button', { name: 'Change exposure' }));
    const dialog = await screen.findByRole('dialog');
    fireEvent.click(within(dialog).getByRole('radio', { name: 'Your tenant and its peers' }));
    fireEvent.click(within(dialog).getByRole('button', { name: 'Expose it to your tenant and its peers' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('You may not expose this employee.');
  });

  it('shows the same sentences without the control to somebody who may not change it', async () => {
    show({ exposure: 'Tenant' }, false);
    expect(await screen.findByText('Only a caller with a credential can read the card of Quinn.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Change exposure' })).toBeNull();
  });
});

describe('try it', () => {
  const update = (over: Partial<A2AStreamUpdate>): A2AStreamUpdate => ({ taskId: 'a2a_1', contextId: 'ctx_1', state: null, text: null, code: null, artifact: false, ...over });

  it('draws each state as it comes, then the result once, and links the stored task', async () => {
    vi.mocked(streamA2AMessage).mockImplementation(async (_tenant, _handle, _message, onUpdate) => {
      onUpdate(update({ state: 'Submitted' })); onUpdate(update({ state: 'Working' })); onUpdate(update({ text: 'It is safe.', artifact: true })); onUpdate(update({ state: 'Completed', text: 'It is safe.' }));
    });
    render(<MemoryRouter><TryItPanel employee={employee({ exposure: 'Tenant' })} /></MemoryRouter>);
    fireEvent.change(screen.getByRole('textbox', { name: 'Message' }), { target: { value: 'Is it safe?' } });
    fireEvent.click(screen.getByRole('button', { name: 'Send' }));
    const steps = await screen.findByRole('list', { name: 'What happened' });
    await waitFor(() => expect(within(steps).getAllByRole('listitem').map((item) => item.querySelector('strong, .tag')?.textContent)).toEqual(['You', 'Received', 'Working', 'Result', 'Completed']));
    expect(within(steps).getAllByText('It is safe.')).toHaveLength(1);
    expect(await screen.findByRole('link', { name: 'Open the task' })).toHaveAttribute('href', '/agent-tasks/tsk_9');
    expect(vi.mocked(streamA2AMessage).mock.lastCall?.slice(0, 3)).toEqual(['default', 'quinn', { text: 'Is it safe?' }]);
  });

  it('answers a task that needs an answer in the same task', async () => {
    vi.mocked(streamA2AMessage).mockImplementationOnce(async (_t, _h, _m, onUpdate) => { onUpdate(update({ state: 'InputRequired', text: 'Which branch?' })); });
    render(<MemoryRouter><TryItPanel employee={employee({ exposure: 'Tenant' })} /></MemoryRouter>);
    fireEvent.change(screen.getByRole('textbox', { name: 'Message' }), { target: { value: 'Review it' } });
    fireEvent.click(screen.getByRole('button', { name: 'Send' }));
    fireEvent.change(await screen.findByRole('textbox', { name: 'Your answer' }), { target: { value: 'main' } });
    fireEvent.click(screen.getByRole('button', { name: 'Answer' }));
    await waitFor(() => expect(vi.mocked(streamA2AMessage).mock.lastCall?.[2]).toEqual({ text: 'main', taskId: 'a2a_1', contextId: 'ctx_1' }));
  });

  it('keeps the message when it could not be sent', async () => {
    vi.mocked(streamA2AMessage).mockRejectedValue(new ApiError('The employee is frozen.', 409, null));
    render(<MemoryRouter><TryItPanel employee={employee({ exposure: 'Tenant' })} /></MemoryRouter>);
    fireEvent.change(screen.getByRole('textbox', { name: 'Message' }), { target: { value: 'Hello' } });
    fireEvent.click(screen.getByRole('button', { name: 'Send' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The employee is frozen.');
    expect(screen.getByRole('textbox', { name: 'Message' })).toHaveValue('Hello');
  });
});

describe('Directory, from outside', () => {
  const entry = (over: Partial<DirectoryEntry>): DirectoryEntry => ({ employeeId: 'emp_qa', name: 'Quinn', handle: 'quinn', title: null, description: null, duties: ['Test'], skills: [], tags: [], shared: false, hasOffice: false, managerEmployeeId: null, managerName: null, full: true, reach: null, ...over });

  it('shows the exposure and the address of each card, and offers to try only what is exposed', async () => {
    vi.mocked(findEmployees).mockResolvedValue(page([entry({}), entry({ employeeId: 'emp_hidden', name: 'Hidden One', handle: 'hidden-one' })]));
    renderAt('/organization?tab=directory');
    const table = await screen.findByRole('table', { name: 'Directory' });
    const exposed = (await within(table).findByRole('link', { name: 'Quinn' })).closest('tr')!;
    await waitFor(() => expect(exposed).toHaveTextContent('Your tenant and its peers'));
    await waitFor(() => expect(within(exposed).getByText('/a2a/default/quinn')).toHaveAttribute('title', 'https://proxy.example/instances/home/a2a/default/quinn/.well-known/agent-card.json'));
    const hidden = within(table).getByRole('link', { name: 'Hidden One' }).closest('tr')!;
    expect(hidden).toHaveTextContent('Not exposed');
    expect(within(hidden).queryByRole('button', { name: /Try/ })).toBeNull();
    fireEvent.click(within(exposed).getByRole('button', { name: 'Try Quinn' }));
    expect(await screen.findByRole('dialog', { name: 'Try Quinn' })).toHaveTextContent('It makes a real task.');
  });
});

describe('Peers', () => {
  it('lists peers and remote employees, and shows a new credential once', async () => {
    vi.mocked(registerPeer).mockResolvedValue({ peer: peer({ id: 'apr_2', name: 'Night bot' }), credential: 'armada_peer_secret' } as never);
    renderAt('/organization?tab=peers');
    const table = await screen.findByRole('table', { name: 'Peers' });
    expect(await within(table).findByRole('link', { name: 'Partner Admiral' })).toHaveAttribute('href', '/peers/apr_1');
    expect(table).toHaveTextContent('60 an hour, 500 a day, 5 at once');
    const remotes = await screen.findByRole('table', { name: 'Remote employees' });
    expect(await within(remotes).findByRole('link', { name: 'Available' })).toHaveAttribute('href', '/employees/emp_remote?tab=agent-card');

    fireEvent.click(screen.getByRole('button', { name: '+ Peer' }));
    const dialog = await screen.findByRole('dialog', { name: 'Add a peer' });
    expect(dialog).toHaveTextContent('It can send tasks to nobody now.');
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Name' }), { target: { value: 'Night bot' } });
    fireEvent.click(within(dialog).getByRole('checkbox', { name: /Quinn/ }));
    fireEvent.click(within(dialog).getByRole('checkbox', { name: /Hidden One/ }));
    expect(dialog).toHaveTextContent('In its list, but not exposed, so it cannot reach them:');
    fireEvent.click(within(dialog).getByRole('button', { name: 'Add peer' }));
    await waitFor(() => expect(registerPeer).toHaveBeenCalledWith({ name: 'Night bot', description: '', employees: ['emp_qa', 'emp_hidden'], duties: [], tasksPerHour: 60, tasksAtOnce: 5, tasksPerDay: 500 }));
    const shown = await screen.findByRole('dialog', { name: 'Credential of Night bot' });
    expect(within(shown).getByDisplayValue('armada_peer_secret')).toBeInTheDocument();
  });

  it('shows the fetched card and what its signature proves after a remote employee is added', async () => {
    vi.mocked(addRemoteEmployee).mockResolvedValue(remote({ cardSigned: false, cardVerified: false }));
    renderAt('/organization?tab=peers');
    fireEvent.click(await screen.findByRole('button', { name: '+ Remote employee' }));
    const form = await screen.findByRole('dialog', { name: 'Add a remote employee' });
    expect(within(form).queryByRole('checkbox', { name: 'Build' })).toBeNull();
    fireEvent.change(within(form).getByRole('textbox', { name: /Address of the agent/ }), { target: { value: 'https://agent.example' } });
    expect(within(form).getByRole('button', { name: 'Add' })).toBeDisabled();
    fireEvent.click(within(form).getByRole('checkbox', { name: 'Judge' }));
    fireEvent.click(within(form).getByRole('button', { name: 'Add' }));
    const done = await screen.findByRole('dialog', { name: 'Harbor Reviewer is added' });
    expect(done).toHaveTextContent('The card is not signed, so nothing proves who wrote it. Check the address.');
    expect(done).toHaveTextContent('Review');
    expect(vi.mocked(addRemoteEmployee).mock.lastCall?.[0]).toMatchObject({ protocol: 'A2A', endpoint: 'https://agent.example', duties: ['Judge'], mcpTool: null });
    fireEvent.click(within(done).getByRole('button', { name: 'Open the employee' }));
    expect(screen.getByTestId('where')).toHaveTextContent('/employees/emp_remote?tab=agent-card');
  });

  it('leaves adding a peer to administrators', async () => {
    Object.assign(auth, { isTenantAdmin: false, isAdmin: false });
    renderAt('/organization?tab=peers');
    await screen.findByRole('table', { name: 'Peers' });
    expect(screen.queryByRole('button', { name: '+ Peer' })).toBeNull();
    expect(screen.getByRole('button', { name: '+ Remote employee' })).toBeInTheDocument();
  });
});

describe('one peer', () => {
  it('says whom it reaches, suspends it and removes it, each after a question', async () => {
    vi.mocked(updatePeer).mockResolvedValue(peer({ state: 'Suspended' }));
    vi.mocked(removePeer).mockResolvedValue(peer({ state: 'Removed' }));
    renderAt('/peers/apr_1');
    const reach = (await screen.findByRole('heading', { name: 'Who it can reach' })).closest('section')!;
    expect(await within(reach).findByRole('link', { name: 'Quinn' })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Suspend' }));
    fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Suspend' }));
    await waitFor(() => expect(updatePeer).toHaveBeenCalledWith('apr_1', { state: 'Suspended' }));
    expect(await screen.findByRole('button', { name: 'Let it send tasks again' })).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Remove' }));
    expect(removePeer).not.toHaveBeenCalled();
    fireEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Remove' }));
    await waitFor(() => expect(removePeer).toHaveBeenCalledWith('apr_1'));
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Edit' })).toBeNull());
  });

  it('says when there is no such peer', async () => {
    vi.mocked(getPeer).mockRejectedValue(new ApiError('no', 404, null));
    renderAt('/peers/apr_x');
    expect(await screen.findByText('Peer not found.')).toBeInTheDocument();
    expect(dashboardBreadcrumbs('/organization', '?tab=peers').map((item) => item.label)).toEqual(['Dashboard', 'Organization', 'Peers']);
  });
});

describe('a changed Agent Card', () => {
  const show = (canChange = true) => render(<MemoryRouter><RemoteAgentPanel employee={remote().employee} canChange={canChange} /></MemoryRouter>);

  it('says what changed and what it means, and uses the new card only after a person accepts', async () => {
    vi.mocked(getRemoteEmployee).mockResolvedValue(remote({ state: 'CardChanged', pendingCardJson: card({ supportedInterfaces: [{ url: 'https://elsewhere.example/a2a' }] }) }, 'abc'));
    vi.mocked(acceptAgentCard).mockResolvedValue(remote());
    show();
    const change = (await screen.findByRole('heading', { name: 'The Agent Card of Harbor Reviewer changed' })).closest('section')!;
    expect(change).toHaveTextContent('Until you accept the new card, Armada sends it no work.');
    expect(change).toHaveTextContent('The new card has no signature that proves who wrote it.');
    const row = within(change).getByRole('rowheader', { name: 'Address work is sent to' }).closest('tr')!;
    expect(row).toHaveTextContent('https://agent.example/a2a');
    expect(row).toHaveTextContent('https://elsewhere.example/a2a');
    fireEvent.click(within(change).getByRole('button', { name: 'Accept the new card' }));
    await waitFor(() => expect(acceptAgentCard).toHaveBeenCalledWith('emp_remote', 'abc'));
    await waitFor(() => expect(screen.queryByRole('heading', { name: /changed/ })).toBeNull());
  });

  it('checks the card on request, and shows the state without the controls to others', async () => {
    vi.mocked(refreshRemoteAgentCard).mockResolvedValue(remote());
    const { unmount } = show();
    fireEvent.click(await screen.findByRole('button', { name: 'Check the card now' }));
    await waitFor(() => expect(pushToast).toHaveBeenCalledWith('success', 'The card is up to date.'));
    unmount();
    show(false);
    expect(await screen.findByText('The signature is valid: the card was not changed since its owner signed it.')).toBeInTheDocument();
    expect(screen.queryByRole('button')).toBeNull();
  });
});

describe('an employee as a tool', () => {
  it('offers it', async () => {
    vi.mocked(getEmployeeMcpTool).mockRejectedValue(new ApiError('none', 404, null));
    vi.mocked(offerEmployeeMcpTool).mockResolvedValue({ employeeId: 'emp_qa', toolName: 'employee_quinn', description: null } as never);
    render(<MemoryRouter><EmployeeToolSection employee={employee({ duties: ['Manage'] })} canChange /></MemoryRouter>);
    expect(await screen.findByText(/^Not offered\./)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Offer as a tool' }));
    expect(await screen.findByText(/^Offered as employee_quinn\./)).toBeInTheDocument();
    expect(offerEmployeeMcpTool).toHaveBeenCalledWith('emp_qa', { toolName: null, description: null });
  });

  it('only takes it back from an employee that takes no questions', async () => {
    vi.mocked(getEmployeeMcpTool).mockResolvedValue({ employeeId: 'emp_qa', toolName: 'employee_quinn', description: null } as never);
    render(<MemoryRouter><EmployeeToolSection employee={employee()} canChange /></MemoryRouter>);
    expect(await screen.findByText(/sessions do not see the tool employee_quinn/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Save' })).toBeNull();
    expect(screen.getByRole('button', { name: 'Stop offering' })).toBeInTheDocument();
  });
});

describe('Outside Agents settings', () => {
  beforeEach(() => {
    vi.mocked(getSettings).mockResolvedValue({ a2A: { enabled: true, publicBaseUrl: null, bindings: ['JSONRPC'], maxMessageBytes: 4194304, previousKeyDays: 7 } } as never);
    vi.mocked(listA2ASigningKeys).mockResolvedValue([{ id: 'csk_1', state: 'Active', createdUtc: '2026-12-01', createdByUserId: null, validUntilUtc: null }] as never);
    vi.mocked(getOutboundAllowedNetworks).mockResolvedValue({ tenantId: 'default', ignoredInHostedMode: false, networks: [{ tenantId: 'default', network: '10.0.0.0/8', reason: 'Build', addedByUserId: 'usr_1', createdUtc: '2026-12-01' }] });
  });

  it('shows the settings and replaces the key after a question', async () => {
    vi.mocked(rotateA2ASigningKey).mockResolvedValue([{ id: 'csk_2', state: 'Active', createdUtc: '2026-12-02', createdByUserId: 'usr_1', validUntilUtc: null }] as never);
    renderAt('/server?tab=a2a');
    expect(await screen.findByText('7 days')).toBeInTheDocument();
    expect(screen.getByText('4096 KB')).toBeInTheDocument();
    await screen.findByText('csk_1');
    fireEvent.click(screen.getByRole('button', { name: 'Replace the key' }));
    expect(rotateA2ASigningKey).not.toHaveBeenCalled();
    fireEvent.click(within(await screen.findByRole('alertdialog', { name: 'Replace the signing key?' })).getByRole('button', { name: 'Replace the key' }));
    expect(await screen.findByText('csk_2')).toBeInTheDocument();
  });

  it('warns when the server is turned off', async () => {
    vi.mocked(getSettings).mockResolvedValue({ a2A: { enabled: false, bindings: [], maxMessageBytes: 1024, previousKeyDays: 1 } } as never);
    renderAt('/server?tab=a2a');
    expect(await screen.findByText(/It is turned off\. Nobody outside Armada can reach any employee/)).toBeInTheDocument();
  });

  it('adds and removes a network, and keeps the others', async () => {
    vi.mocked(setOutboundAllowedNetworks).mockImplementation(async (rows) => ({ tenantId: 'default', ignoredInHostedMode: false, networks: rows.map((row) => ({ tenantId: 'default', reason: null, addedByUserId: 'usr_1', createdUtc: '', ...row })) }) as never);
    renderAt('/server?tab=a2a');
    await screen.findByText('10.0.0.0/8');
    const field = screen.getByRole('textbox', { name: 'Address or range' });
    fireEvent.change(field, { target: { value: 'build.local' } });
    expect(screen.getByRole('button', { name: 'Allow' })).toBeDisabled();
    expect(screen.getByText(/Names are not accepted/)).toBeInTheDocument();
    fireEvent.change(field, { target: { value: '192.168.1.5' } });
    fireEvent.click(screen.getByRole('button', { name: 'Allow' }));
    await waitFor(() => expect(setOutboundAllowedNetworks).toHaveBeenCalledWith([{ network: '10.0.0.0/8', reason: 'Build' }, { network: '192.168.1.5' }]));
    fireEvent.click(await screen.findByRole('button', { name: 'Remove 10.0.0.0/8' }));
    fireEvent.click(within(await screen.findByRole('alertdialog', { name: 'Stop allowing 10.0.0.0/8?' })).getByRole('button', { name: 'Remove' }));
    await waitFor(() => expect(setOutboundAllowedNetworks).toHaveBeenCalledTimes(2));
    expect(vi.mocked(setOutboundAllowedNetworks).mock.lastCall?.[0]).toEqual([]);
  });
});
