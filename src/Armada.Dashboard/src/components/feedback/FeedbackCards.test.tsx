import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import type { ReactNode } from 'react';
import type { Dispute, Escalation, Finding, InboxItem } from 'armada-ai-client/types/models';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({
  answerEscalation: vi.fn(), decideDispute: vi.fn(), snoozeInboxItem: vi.fn(), getEmployee: vi.fn(), listUsers: vi.fn(), getFreeze: vi.fn(), enumerateGuardEvents: vi.fn(), settleFreeze: vi.fn(),
  enumerateBudgets: vi.fn(), setBudget: vi.fn(), clearBudget: vi.fn(), answerInboxItem: vi.fn(), listEmployees: vi.fn(), enumerateFindings: vi.fn(), getDispute: vi.fn(),
  getGuards: vi.fn(), getEffectiveGuards: vi.fn(), setGuardLimit: vi.fn(), sendAgentMessage: vi.fn(),
}));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ user: { user: { id: 'usr_1' } }, isAdmin: false, isTenantAdmin: true }) }));
vi.mock('../../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../../lib/useLiveRefresh', () => ({ useLiveRefresh: () => {} }));
vi.mock('../../lib/employees', async (original) => ({ ...(await original<object>()), listWorkingEmployees: () => Promise.resolve([]) }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en', formatDateTime: (utc: string) => utc, formatRelativeTime: (utc: string) => utc }) };
});

import ContactEmployee from '../employees/ContactEmployee';
import Budgets from '../guards/Budgets';
import GuardFreezeCard from '../guards/GuardFreezeCard';
import GuardLimits from '../guards/GuardLimits';
import InboxGroup from '../inbox/InboxGroup';
import DisputeView from './DisputeView';
import EscalationCard from './EscalationCard';
import FindingsTable from './FindingsTable';

const ESCALATION = {
  id: 'esc_1', state: 'Open', question: 'Refund after 90 days?', context: 'A bank transfer costs 4 dollars.', options: [{ label: 'No' }, { label: 'Yes', detail: 'By transfer.' }], recommendation: 2,
  severity: 'Normal', blocking: true, level: 'Person', heldSinceUtc: 'x', employeeId: 'emp_b', createdUtc: 'earlier', lastUpdateUtc: 'x',
} as unknown as Escalation;
const DISPUTE = {
  id: 'fnd_1', state: 'Open', subject: 'It pays twice.', blocking: true, author: { employeeId: 'emp_r', text: 'It does.', evidence: null }, addressee: { employeeId: 'emp_b', text: 'It cannot.', evidence: null },
  level: 'Person', heldSinceUtc: 'x', createdUtc: 'x', lastUpdateUtc: 'x',
} as unknown as Dispute;
const FREEZE_ITEM = {
  kind: 'guard_freeze', severity: 'Critical', title: 'Frozen', detail: 'x', entityType: 'freeze', entityId: 'frz_1', href: '/', lineageId: 'lin_1', options: ['release', 'raise_limit', 'close_lineage'],
  messageParams: { guard: 'LineageWork', used: '201', limit: '200' },
} as unknown as InboxItem;
const page = (objects: unknown[]) => ({ objects, totalRecords: objects.length, totalPages: 1 });
const show = (node: ReactNode) => render(<MemoryRouter>{node}</MemoryRouter>);

beforeEach(() => {
  localStorage.clear();
  vi.clearAllMocks();
  api.getEmployee.mockImplementation((id: string) => Promise.resolve({ id, name: id === 'emp_r' ? 'Noor' : id === 'emp_x' ? 'Iris' : 'Mia' }));
  api.listUsers.mockResolvedValue(page([]));
  api.getFreeze.mockRejectedValue(new Error('not read'));
  api.enumerateGuardEvents.mockResolvedValue(page([]));
});

describe('a question that went up', () => {
  it('is answered in place, with everything needed on the card', async () => {
    const changed = vi.fn();
    api.answerEscalation.mockResolvedValue({ ...ESCALATION, state: 'Answered', answerOption: 2, answerText: 'Once.' });
    show(<EscalationCard escalation={ESCALATION} onChanged={changed} />);
    expect(screen.getByText('The work stands still until you answer.')).toBeInTheDocument();
    expect(screen.getByRole('radio', { name: /2\. Yes.*Recommended/ })).not.toBeChecked();
    expect(screen.getByRole('button', { name: 'Send the answer' })).toBeDisabled();
    await userEvent.click(screen.getByRole('radio', { name: /2\. Yes/ }));
    await userEvent.type(screen.getByRole('textbox'), 'Once.');
    await userEvent.click(screen.getByRole('button', { name: 'Send the answer' }));
    expect(api.answerEscalation).toHaveBeenCalledWith('esc_1', { option: 2, answer: 'Once.' });
    expect(await screen.findByText('Answered: Yes: Once.')).toBeInTheDocument();
    expect(changed).toHaveBeenCalled();
  });

  it('keeps what was written when the answer is refused', async () => {
    api.answerEscalation.mockRejectedValue(new Error('This person may not answer it.'));
    show(<EscalationCard escalation={{ ...ESCALATION, options: [] }} onChanged={vi.fn()} />);
    await userEvent.type(screen.getByLabelText('Your answer'), 'No.');
    await userEvent.click(screen.getByRole('button', { name: 'Send the answer' }));
    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(screen.getByLabelText('Your answer')).toHaveValue('No.');
  });
});

describe('an answer that came second', () => {
  it('leaves a question answered on another device without its form, and has the list read again', async () => {
    const { ApiError } = await import('armada-ai-client');
    const gone = vi.fn();
    api.answerEscalation.mockRejectedValue(new ApiError('You already answered this on your phone: Yes. Your answer was not saved.', 409, { code: 'AlreadyAnswered', answeredUtc: '2026-12-22T10:00:00Z' }));
    show(<EscalationCard escalation={ESCALATION} onChanged={vi.fn()} onGone={gone} />);
    await userEvent.click(screen.getByRole('radio', { name: /1\. No/ }));
    await userEvent.click(screen.getByRole('button', { name: 'Send the answer' }));
    expect(await screen.findByRole('status')).toHaveTextContent('You already answered this on your phone');
    expect(screen.queryByRole('button', { name: 'Send the answer' })).not.toBeInTheDocument();
    expect(gone).toHaveBeenCalled();
  });

  it('leaves a dispute decided elsewhere without its Decide button', async () => {
    const { ApiError } = await import('armada-ai-client');
    const gone = vi.fn();
    api.decideDispute.mockRejectedValue(new ApiError('Ada decided this: The finding stands. Your answer was not saved.', 409, { code: 'DisputeDecided', answeredUtc: '2026-12-22T10:00:00Z' }));
    show(<DisputeView dispute={DISPUTE} onDecided={vi.fn()} onGone={gone} />);
    await userEvent.click(screen.getByRole('radio', { name: /The finding stands/ }));
    await userEvent.type(screen.getByRole('textbox'), 'Fix it.');
    await userEvent.click(screen.getByRole('button', { name: 'Decide' }));
    expect(await screen.findByRole('status')).toHaveTextContent('Ada decided this');
    expect(screen.queryByRole('button', { name: 'Decide' })).not.toBeInTheDocument();
    expect(gone).toHaveBeenCalled();
  });
});

describe('a dispute', () => {
  it('shows both sides and takes a decision with a reason', async () => {
    const decided = vi.fn();
    api.decideDispute.mockResolvedValue({ ...DISPUTE, state: 'Decided', decision: 'Uphold' });
    show(<DisputeView dispute={DISPUTE} onDecided={decided} />);
    expect(within(screen.getByRole('region', { name: 'Raised the finding' })).getByText('It does.')).toBeInTheDocument();
    expect(within(screen.getByRole('region', { name: 'Does not agree' })).getByText('It cannot.')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('radio', { name: /The finding stands/ }));
    expect(screen.getByRole('button', { name: 'Decide' })).toBeDisabled();
    await userEvent.type(screen.getByRole('textbox'), 'Fix it.');
    await userEvent.click(screen.getByRole('button', { name: 'Decide' }));
    await waitFor(() => expect(decided).toHaveBeenCalled());
    expect(api.decideDispute).toHaveBeenCalledWith('fnd_1', { decision: 'Uphold', reason: 'Fix it.' });
  });

  it('says who decided what, and why', () => {
    show(<DisputeView dispute={{ ...DISPUTE, state: 'Decided', decision: 'Overrule', decisionReason: 'The bank refuses it.', decidedByEmployeeId: 'emp_r', decidedUtc: 'today' }} onDecided={vi.fn()} />);
    expect(screen.getByText('Decision: The finding is dropped')).toBeInTheDocument();
    expect(screen.getByText('The bank refuses it.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Decide' })).toBeNull();
  });
});

describe('a stop by a limit', () => {
  it('explains itself and goes on when told to', async () => {
    api.settleFreeze.mockResolvedValue({});
    show(<GuardFreezeCard item={FREEZE_ITEM} onChanged={vi.fn()} />);
    expect(screen.getByText('One request has caused 201 missions and answers. The limit is 200.')).toBeInTheDocument();
    expect(screen.getByText('How many missions and answers one request may cause in all.', { exact: false })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Let it go on' }));
    expect(await screen.findByText('It goes on.')).toBeInTheDocument();
  });

  it('takes a higher limit only above what is used', async () => {
    show(<GuardFreezeCard item={FREEZE_ITEM} onChanged={vi.fn()} />);
    await userEvent.click(screen.getByRole('button', { name: 'Go on with a higher limit' }));
    const dialog = await screen.findByRole('dialog');
    await userEvent.type(within(dialog).getByRole('spinbutton'), '201');
    expect(within(dialog).getByRole('button', { name: 'Go on' })).toBeDisabled();
    await userEvent.clear(within(dialog).getByRole('spinbutton'));
    await userEvent.type(within(dialog).getByRole('spinbutton'), '300');
    expect(within(dialog).getByRole('button', { name: 'Go on' })).toBeEnabled();
  });
});

describe('the findings table', () => {
  it('says in one row who raised it, for whom, what was done, whether it was accepted and who decided', async () => {
    const finding = {
      id: 'fnd_1', state: 'Closed', subjectKind: 'Change', severity: 'Blocking', scenario: 'It pays twice.', file: 'a.ts', line: 3, authorEmployeeId: 'emp_r', authorEmployeeName: 'Noor',
      addresseeEmployeeId: 'emp_b', addresseeEmployeeName: 'Mia', disposition: 'Rejected', verification: 'Reopened', createdUtc: 'x',
    } as unknown as Finding;
    api.getDispute.mockResolvedValue({ ...DISPUTE, state: 'Decided', decision: 'Overrule', decidedByEmployeeId: 'emp_x' });
    api.enumerateFindings.mockResolvedValue(page([finding]));
    show(<FindingsTable tableKey="test" emptyMessage="none" />);
    const row = (await screen.findByRole('link', { name: 'It pays twice.' })).closest('tr')!;
    expect(await within(row).findByText('The finding is dropped')).toBeInTheDocument();
    expect(await within(row).findByText('Iris')).toBeInTheDocument();
    for (const text of ['Noor', 'Mia', 'Rejected', 'Not accepted', 'Settled']) expect(within(row).getByText(text)).toBeInTheDocument();
  });
});

describe('budgets', () => {
  it('start empty, with no suggested figure', async () => {
    api.enumerateBudgets.mockResolvedValue(page([]));
    show(<Budgets />);
    const empty = (await screen.findByText('No budget is set')).parentElement!;
    expect(empty.textContent).not.toMatch(/\d/);
    await userEvent.click(screen.getByRole('button', { name: 'Set a budget' }));
    const dialog = await screen.findByRole('dialog');
    expect(within(dialog).getByLabelText('Number of tokens')).toHaveDisplayValue('');
    expect(within(dialog).getByRole('button', { name: 'Save' })).toBeDisabled();
  });
});

describe('the limits', () => {
  it('show the number in force, how much is used and where it comes from', async () => {
    const guards = [{ guard: 'HopLimit', counts: 'x', action: 'Refuse', escalates: false, tripsAtLimit: false, advice: '', limits: [{ setting: 'hopLimit', unit: 'hops', enabled: true, limit: 8, source: 'Tenant', sourceId: null, used: 5 }] }];
    api.getGuards.mockResolvedValue({ server: guards, set: [{ scope: 'Tenant', scopeId: 'default', setting: 'hopLimit' }], stricterOnly: false });
    api.getEffectiveGuards.mockResolvedValue({ employeeId: null, lineageId: null, guards });
    show(<GuardLimits />);
    const row = (await screen.findByText('Hands from agent to agent')).closest('tr')!;
    for (const text of ['8 hands', '5 of 8', 'The next one is refused', 'Set for this tenant']) expect(within(row).getByText(text)).toBeInTheDocument();
    expect(within(row).getByRole('button', { name: 'Undo change' })).toBeInTheDocument();
  });
});

describe('a group of Needs You', () => {
  it('answers all its items at once after asking', async () => {
    const changed = vi.fn();
    api.answerInboxItem.mockResolvedValue({});
    const items = ['msn_1', 'msn_2'].map((id) => ({ ...FREEZE_ITEM, kind: 'failed', id, entityId: id, options: ['restart', 'cancel'], groupKey: 'g', groupAnswer: true })) as unknown as InboxItem[];
    show(<InboxGroup items={items} open onSent={vi.fn()} onChanged={changed}><span>rows</span></InboxGroup>);
    expect(screen.getByText('2 failed missions of one piece of work')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Restart all' }));
    await userEvent.click(within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Restart all' }));
    await waitFor(() => expect(changed).toHaveBeenCalled());
    expect(api.answerInboxItem.mock.calls).toEqual([['msn_1', { option: 'restart' }], ['msn_2', { option: 'restart' }]]);
  });
});

describe('reaching an employee', () => {
  it('offers a conversation and a message, each with when it is read', async () => {
    const talk = vi.fn();
    show(<ContactEmployee employee={{ id: 'emp_b', name: 'Mia', hasOffice: false } as never} onTalk={talk} starting={false} frozen={false} />);
    expect(screen.getByText('A conversation. It answers now, while you wait.')).toBeInTheDocument();
    expect(screen.getByText('A note. It reads it at its next run, and nobody waits.', { exact: false })).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Talk' }));
    expect(talk).toHaveBeenCalled();
    await userEvent.click(screen.getByRole('button', { name: 'Leave a message' }));
    expect(await screen.findByRole('dialog', { name: 'Leave Mia a message' })).toBeInTheDocument();
  });

  it('takes no message while it is frozen', () => {
    show(<ContactEmployee employee={{ id: 'emp_b', name: 'Mia', hasOffice: true } as never} onTalk={vi.fn()} starting={false} frozen />);
    expect(screen.getByRole('button', { name: 'Leave a message' })).toBeDisabled();
    expect(screen.getByRole('link', { name: 'Talk' })).toBeInTheDocument();
  });
});
