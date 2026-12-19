import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import AssignmentBlockerCard from './AssignmentBlockerCard';
import type { MissionAssignmentBlocker } from 'armada-ai-client/types/models';

vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (s: string) => s, formatDateTime: (s: string) => s }) }));
const base: MissionAssignmentBlocker = { reason: 'VoyageMissionLimit', summary: 'Two running, limit two.', untilUtc: null, dependsOnMissionId: null, blockingMissionIds: [], captains: [], computedUtc: '' };
it('shows a compact next-step link to the real vessel edit form', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, advice: [{ text: 'Raise the limit from 2 to 3.', action: 'EditVessel', targetId: 'vsl_one' }] }} /></MemoryRouter>);
  expect(screen.getByRole('region', { name: 'Next steps' })).toHaveTextContent('Raise the limit from 2 to 3.');
  expect(screen.getByRole('link', { name: 'Edit vessel limits' })).toHaveAttribute('href', '/vessels/vsl_one?edit=1');
  expect(screen.getByRole('link')).toHaveClass('btn', 'btn-sm');
});
it('retains the remedy for a reader without a configuration action', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, advice: [{ text: 'Ask an admin to review capacity.', action: null }] }} /></MemoryRouter>);
  expect(screen.getByText('Ask an admin to review capacity.')).toBeInTheDocument();
  expect(screen.queryByRole('link')).not.toBeInTheDocument();
});
it('explains a login concurrency hold and links to the Logins tab', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'LoginConcurrencyLimit', summary: 'Login busy.' }} /></MemoryRouter>);
  const region = screen.getByRole('region', { name: 'Runtime login' });
  expect(region).toHaveTextContent(/raise Maximum concurrent missions on the login/);
  expect(screen.getByRole('link', { name: 'Edit login limit' })).toHaveAttribute('href', '/captains?tab=logins');
});
it('shows the sign-in step for a signed-out login and the cooldown end for a cooling login', () => {
  const { unmount } = render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'NoEligibleCaptain', selectionReasonCode: 'LoginSignedOut' }} /></MemoryRouter>);
  // The reason text shows once (in the summary); the login section adds only the action.
  expect(screen.getAllByText('usageSelection.reason.loginSignedOut')).toHaveLength(1);
  expect(screen.getAllByRole('link', { name: 'Open Logins' })).toHaveLength(1);
  unmount();
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'NoEligibleCaptain', selectionReasonCode: 'LoginCooldown', selectionNextReconsiderUtc: '2026-11-28T15:00:00Z' }} /></MemoryRouter>);
  expect(screen.getByText(/Cooldown ends/)).toBeInTheDocument();
});
it('asks to reactivate a drained login (LoginInactive)', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'LoginInactive' as MissionAssignmentBlocker['reason'] }} /></MemoryRouter>);
  expect(screen.getByRole('region', { name: 'Runtime login' })).toHaveTextContent('usageSelection.reason.loginInactive');
  expect(screen.getByRole('link', { name: 'Open Logins' })).toHaveAttribute('href', '/captains?tab=logins');
});
it('asks to update a Harbor that lacks runtime logins when a server sends that reason', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'HarborLacksRuntimeLogins' as MissionAssignmentBlocker['reason'] }} /></MemoryRouter>);
  expect(screen.getByRole('link', { name: 'Open Harbors' })).toHaveAttribute('href', '/configuration?tab=harbors');
});
it('adds no login section for other reasons', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={base} /></MemoryRouter>);
  expect(screen.queryByRole('region', { name: 'Runtime login' })).toBeNull();
});
it('says who holds a mission that waits for a plan change', () => {
  render(<MemoryRouter><AssignmentBlockerCard blocker={{ ...base, reason: 'AwaitingAmendment' as MissionAssignmentBlocker['reason'], summary: 'english', summaryKey: 'Finding {{finding}} says the plan is wrong. {{holder}} is answering it in mission {{mission}}.', summaryParams: { finding: 'fnd_1', holder: 'Planner Ana', mission: 'msn_plan' }, blockingMissionIds: ['msn_plan'] }} /></MemoryRouter>);
  expect(screen.getByText('Finding fnd_1 says the plan is wrong. Planner Ana is answering it in mission msn_plan.')).toBeInTheDocument();
  expect(screen.getByText('Waiting for a plan change')).toBeInTheDocument();
  expect(screen.queryByText('Pending')).toBeNull();
});
