import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { AuthorityPreviewLine, ExecutiveCreateRequest, ExecutivePreview, StandingOrderDefinition } from 'armada-ai-client/types/models';
import { ApiError, createExecutive, listCaptains, listExecutiveTemplates, listFleets, listUsers, listVessels, previewExecutive } from 'armada-ai-client';
import ExecutiveCreate from './ExecutiveCreate';
import { PERMISSION_TEXT } from '../lib/executives';
import { translateTemplate } from '../i18n/runtime';

vi.mock('armada-ai-client', async (importOriginal) => ({
  ...await importOriginal<typeof import('armada-ai-client')>(),
  createExecutive: vi.fn(), listCaptains: vi.fn(), listExecutiveTemplates: vi.fn(), listFleets: vi.fn(), listUsers: vi.fn(), listVessels: vi.fn(), previewExecutive: vi.fn(),
}));
const localeValue = { t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params), locale: 'en' };
vi.mock('../context/LocaleContext', () => ({ useLocale: () => localeValue }));
vi.mock('../context/NotificationContext', () => ({ useNotifications: () => ({ pushToast: vi.fn() }) }));
vi.mock('../context/AuthContext', () => ({ useAuth: () => ({ isTenantAdmin: true, isAdmin: false, user: { user: { id: 'usr_1', tenantId: 'default' } } }) }));

const ORDER: StandingOrderDefinition = {
  title: 'Issues', objective: 'Look at new issues.', healthy: 'Every issue is sorted.', mayDo: 'Have an issue sorted.', escalateTo: null, schedule: 'Interval', minIntervalMinutes: 240, maxIntervalMinutes: 1440,
  cronExpression: null, timeZone: null, action: 'Wake', vesselId: null, pipeline: null, instructions: null, catchUp: 'Skip',
};
const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects }) as never;
const line = (kind: AuthorityPreviewLine['kind'], over: Partial<AuthorityPreviewLine> = {}): AuthorityPreviewLine => ({ kind, withoutAsking: false, text: '', itemIds: [], grants: [], captainsCanAnyway: false, canBeGranted: true, ...over });

function previewOf(body: ExecutiveCreateRequest): ExecutivePreview {
  const starts = body.startingPoint !== 'AskFirst';
  return {
    employeeId: '', employeeName: '', authority: [], captains: { allowed: 1, supportApproval: 0, supportedRuntimes: ['ClaudeCode', 'Codex'] },
    lines: [
      line('Dispatch', starts ? { withoutAsking: true, grants: [{ itemId: null, limits: [{ text: 'Only in: vessel app.', textKey: 'Only in: {{names}}.', textParams: { names: 'vessel app' } }] }] } : {}),
      line('Land', { captainsCanAnyway: true }), line('Retire'), line('SetStandingOrders', { canBeGranted: false }),
    ],
    containment: { level: 'Shared', protects: 'Captains run under one account.', protectsKey: '', reason: 'No sandbox.', reasonKey: '', reasonParams: null, recommendation: null, recommendationKey: null },
    notCovered: ['Acts that stay with a person.'],
  };
}

function Where() {
  const location = useLocation();
  return <output data-testid="where">{location.pathname}{location.search}</output>;
}

async function open() {
  render(<MemoryRouter initialEntries={['/executives/new']}><Routes><Route path="/executives/new" element={<ExecutiveCreate />} /><Route path="*" element={null} /></Routes><Where /></MemoryRouter>);
  await screen.findByRole('radio', { name: /VP of Product/ });
}

beforeEach(() => {
  vi.resetAllMocks();
  vi.mocked(listExecutiveTemplates).mockResolvedValue({ templates: [{ id: 'VpOfProduct', title: 'VP of Product', description: 'Looks after a product.', promptTemplateName: 'x', standingOrder: ORDER }] });
  vi.mocked(listVessels).mockResolvedValue(page([{ id: 'vsl_1', name: 'app' }, { id: 'vsl_2', name: 'site' }]));
  vi.mocked(listFleets).mockResolvedValue(page([]));
  vi.mocked(listCaptains).mockResolvedValue(page([{ id: 'cpt_1', name: 'Red', runtime: 'Codex' }]));
  vi.mocked(listUsers).mockResolvedValue(page([]));
  vi.mocked(previewExecutive).mockImplementation(async (body) => previewOf(body));
  vi.mocked(createExecutive).mockResolvedValue({ id: 'emp_9', name: 'Nora' } as never);
});

const preview = () => screen.getByRole('complementary', { name: 'What this means' });

describe('New executive', () => {
  it('starts with nothing ticked and says in plain words what that means', async () => {
    await open();
    expect(screen.getByRole('radio', { name: /Ask First/ })).toBeChecked();
    for (const box of screen.getAllByRole('checkbox', { hidden: true })) expect(box).not.toBeChecked();
    expect(await within(preview()).findByText(/Nothing\. It can read and suggest/)).toBeInTheDocument();
    expect(within(preview()).getByText('Captains run under one account.')).toBeInTheDocument();
    expect(within(preview()).getByText('Acts that stay with a person.')).toBeInTheDocument();
    expect(within(preview()).getByText(/None of these captains can wait for your approval.*ClaudeCode, Codex/)).toBeInTheDocument();
    expect(screen.queryByText(/budget/i)).toBeNull();
  });

  it('never says that it would ask about something a captain can do anyway', async () => {
    await open();
    const asks = (await within(preview()).findByRole('heading', { name: 'Asks you first' })).nextElementSibling as HTMLElement;
    expect(asks).not.toHaveTextContent(PERMISSION_TEXT.Land.name);
    expect(asks).not.toHaveTextContent(PERMISSION_TEXT.SetStandingOrders.name);
    expect(within(preview()).getByText('Asks first, but a captain can get around it')).toBeInTheDocument();
    expect(within(preview()).getByText(PERMISSION_TEXT.Land.name)).toBeInTheDocument();
  });

  it('is filled in with the keyboard, shows the limits and opens what it made', async () => {
    const person = userEvent.setup();
    await open();
    await person.click(screen.getByLabelText('Name'));
    await person.keyboard('Nora');
    screen.getByRole('radio', { name: /Ask First/ }).focus();
    await person.keyboard('{ArrowDown}');
    expect(screen.getByRole('radio', { name: /^Dispatch/ })).toBeChecked();
    expect(preview()).toHaveTextContent('Choose where it may work');
    screen.getByRole('checkbox', { name: 'app' }).focus();
    await person.keyboard(' ');
    expect(await within(preview()).findByText('Only in: vessel app.')).toBeInTheDocument();
    await person.click(screen.getByRole('button', { name: 'Create executive' }));
    await waitFor(() => expect(screen.getByTestId('where')).toHaveTextContent('/executives/emp_9'));
    expect(vi.mocked(createExecutive).mock.calls[0][0]).toMatchObject({ name: 'Nora', startingPoint: 'Dispatch', reach: [{ kind: 'Vessel', value: 'vsl_1' }], authority: [] });
  });

  it('takes a mix of permissions and says that it is one', async () => {
    const person = userEvent.setup();
    await open();
    await person.click(screen.getByText('Choose each permission yourself'));
    await person.click(screen.getByRole('checkbox', { name: 'Add employees to its team' }));
    expect(screen.getByText('You chose your own mix of permissions below.')).toBeInTheDocument();
    expect(screen.getByLabelText('How many employees may it have?')).toHaveValue(5);
    await waitFor(() => expect(vi.mocked(previewExecutive)).toHaveBeenLastCalledWith(expect.objectContaining({ authority: [{ kind: 'Hire', headcountLimit: 5 }] })));
  });

  it('points at the part that is missing and creates nothing', async () => {
    const person = userEvent.setup();
    await open();
    await person.click(screen.getByRole('button', { name: 'Create executive' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Give the executive a name.');
    expect(screen.getByLabelText('Name')).toHaveFocus();
    expect(createExecutive).not.toHaveBeenCalled();
  });

  it('keeps the form and words the refusal when the plan is full', async () => {
    const person = userEvent.setup();
    vi.mocked(createExecutive).mockRejectedValue(new ApiError('x', 409, { code: 'TenantLimitExceeded', kind: 'Executives', limit: 1 }));
    await open();
    await person.type(screen.getByLabelText('Name'), 'Nora');
    await person.click(screen.getByRole('button', { name: 'Create executive' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Your plan has room for 1 executives besides the built-in one');
    expect(screen.getByLabelText('Name')).toHaveValue('Nora');
  });

  it('shows the standing order of the template, and starts it only when asked', async () => {
    const person = userEvent.setup();
    await open();
    expect(screen.getByText(/Nothing yet\. It works only when somebody talks to it\./)).toBeInTheDocument();
    await person.click(screen.getByRole('radio', { name: /VP of Product/ }));
    const start = screen.getByRole('checkbox', { name: 'Start it as soon as the executive is created' });
    expect(start).not.toBeChecked();
    expect(screen.getByText('It is kept as a draft and wakes nobody until you start it.')).toBeInTheDocument();
    expect(screen.getByText('Every 4 hours to 1 day')).toBeInTheDocument();
    await person.click(screen.getByText('Read it in full or change it'));
    const objective = screen.getByLabelText('What it watches or does');
    await person.clear(objective);
    await person.type(screen.getByLabelText('Name'), 'Nora');
    await person.click(screen.getByRole('button', { name: 'Create executive' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Write what it should watch or do.');
    await person.type(objective, 'Look at the issues of the app.');
    await person.click(start);
    await person.click(screen.getByRole('button', { name: 'Create executive' }));
    await waitFor(() => expect(createExecutive).toHaveBeenCalled());
    expect(vi.mocked(createExecutive).mock.calls[0][0]).toMatchObject({ template: 'VpOfProduct', startStandingOrder: true, standingOrder: { objective: 'Look at the issues of the app.', minIntervalMinutes: 240 } });
  });
});
