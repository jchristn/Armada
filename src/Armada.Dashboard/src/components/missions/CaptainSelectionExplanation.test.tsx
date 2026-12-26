import { fireEvent, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { getCaptainSelection, getCaptainSelectionDecision, getRuntimeLogin, previewCaptainSelection } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import type { CaptainSelectionDecisionDetail, CaptainSelectionDecisionView, CaptainSelectionSummary, RuntimeLogin } from 'armada-ai-client/types/models';
import CaptainSelectionCard from './CaptainSelectionCard';
import { hasExplanation } from './SelectionExplanation';

vi.mock('armada-ai-client', () => ({
  isApiStatus: () => false, apiErrorMessage: (error: Error) => error.message, authorizeCaptainSelectionRecovery: vi.fn(), getCaptainSelection: vi.fn(),
  getCaptainSelectionHistory: vi.fn(), getCaptainSelectionDecision: vi.fn(), previewCaptainSelection: vi.fn(), getRuntimeLogin: vi.fn(),
  ApiError: class ApiError extends Error { constructor(message: string, public status: number, public data: unknown) { super(message); } },
}));
const locale = {
  locale: 'en', t: (key: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', key, null, params),
  formatDateTime: (value: string | null | undefined) => value ?? '',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => locale }));
vi.mock('../../context/WebSocketContext', () => ({ useCaptainSelectionRevision: () => 0 }));

const login = (id: string, accountEmail: string): RuntimeLogin => ({
  id, name: accountEmail, runtime: 'ClaudeCode', hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false, accountEmail, status: 'SignedIn',
  active: true, createdUtc: '2026-11-01T00:00:00Z', lastUpdateUtc: '2026-11-01T00:00:00Z',
});
const base: CaptainSelectionDecisionView = {
  id: 'csd_1', tenantId: 'tenant', missionId: 'msn_one', trigger: 'Dispatch', outcome: 'Admitted', mode: 'Enforce', strategy: 'MostRemainingAllowance',
  selectedCaptainId: 'cpt_one', selectedCaptainName: 'claude-1', selectedCaptainAvailable: true, reasonCode: 'SelectedForHeadroom',
  algorithmVersion: 'v1', policyRevisionId: 'p', evaluatedUtc: '2026-11-28T12:00:00Z',
};
const explained: CaptainSelectionDecisionView = {
  ...base, target: { kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true }, targetSource: 'Stage',
  effectiveStrategy: 'MostRemainingAllowance', strategySource: 'Employee', selectedLoginId: 'rlg_found', selectedBand: 'Comfortable',
  selectedAvailablePercent: 62, selectedRoutingBucket: 'RequestedTarget',
};
const summaryOf = (d: CaptainSelectionDecisionView | null): CaptainSelectionSummary => ({
  missionId: 'msn_one', currentMode: 'Enforce', currentStrategy: 'MostRemainingAllowance', historyAvailable: !!d, currentAttempt: d, latestDecision: d,
});
const page = <T,>(objects: T[]) => ({ success: true, totalRecords: objects.length, totalMs: 1, objects });

function mount(status = 'InProgress') { return render(<MemoryRouter><CaptainSelectionCard missionId="msn_one" status={status} /></MemoryRouter>); }

describe('captain selection explanation (1.6.0)', () => {
  beforeEach(() => {
    vi.mocked(getRuntimeLogin).mockReset().mockImplementation(async (id: string) => {
      if (id === 'rlg_found') return login(id, 'foundation@example.org');
      if (id === 'rlg_personal') return login(id, 'personal@example.com');
      throw new Error('not found');
    });
  });

  it('shows the target, its source, the strategy and its source, and the chosen login with band and percent left', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(explained));
    mount();
    expect(await screen.findByText('Lowest usage of Claude Code (strict)')).toBeInTheDocument();
    expect(screen.getByText('from the pipeline stage')).toBeInTheDocument();
    expect(screen.getByText('from the employee')).toBeInTheDocument();
    expect(screen.getAllByText('Lowest usage').length).toBeGreaterThan(0);
    // One plain sentence first answers "why this login" (UX pass 2, task b).
    expect(await screen.findByTestId('selection-why')).toHaveTextContent('Runs as foundation@example.org because that login had the most allowance left (62%) of the captains that matched.');
    const link = await screen.findByRole('link', { name: 'foundation@example.org' });
    expect(link).toHaveAttribute('href', '/captains/logins/rlg_found');
    expect(screen.getByText('Comfortable')).toBeInTheDocument();
    expect(screen.getByText('62% left')).toBeInTheDocument();
    expect(screen.getByText('Requested target')).toBeInTheDocument();
  });

  it('falls back to the login id when the login cannot be read, and says host default without a login', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...explained, selectedLoginId: 'rlg_gone' }));
    const { unmount } = mount();
    expect(await screen.findByRole('link', { name: 'rlg_gone' })).toBeInTheDocument();
    unmount();
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...explained, selectedLoginId: null, target: null, targetSource: null }));
    mount();
    expect(await screen.findByText('Host default login')).toBeInTheDocument();
    expect(screen.getByText('Automatic routing')).toBeInTheDocument();
  });

  it('shows nothing new for an older decision without explanation fields', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(base));
    mount();
    expect(await screen.findByText('claude-1')).toBeInTheDocument();
    expect(screen.queryByText('Asked for')).toBeNull();
    expect(getRuntimeLogin).not.toHaveBeenCalled();
    expect(hasExplanation(base)).toBe(false);
    expect(hasExplanation(explained)).toBe(true);
    expect(hasExplanation(null)).toBe(false);
  });

  it('keeps the no decision state', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(null));
    mount();
    expect(await screen.findByText('Selection history was not recorded for this attempt.')).toBeInTheDocument();
  });

  it('lists each candidate login and why a selectable candidate lost', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(explained));
    vi.mocked(getCaptainSelectionDecision).mockResolvedValue({
      decision: explained,
      policy: { reservePercent: 10, perAttemptReservationPercent: 2 } as CaptainSelectionDecisionDetail['policy'],
      candidates: page([
        { captainId: 'cpt_one', captainName: 'claude-1', captainAvailable: true, rank: 1, band: 'Comfortable', reasonCode: 'SufficientHeadroom', availablePercent: 62, canSelect: true, actualSelection: true, hypotheticalSelection: false, loginId: 'rlg_found' },
        { captainId: 'cpt_two', captainName: 'claude-2', captainAvailable: true, rank: 2, band: 'Constrained', reasonCode: 'SufficientHeadroom', availablePercent: 30, canSelect: true, actualSelection: false, hypotheticalSelection: false, loginId: 'rlg_personal', lossReasonCode: 'LessRemainingAllowance' },
        { captainId: 'cpt_three', captainName: 'claude-3', captainAvailable: true, rank: 3, band: 'Blocked', reasonCode: 'LoginSignedOut', canSelect: false, actualSelection: false, hypotheticalSelection: false, loginId: null },
      ]),
      executionEvents: page([]),
    });
    mount();
    fireEvent.click(await screen.findByRole('button', { name: /Compare/ }));
    const table = await screen.findByRole('table', { name: /Comparison|comparison/ });
    expect(await within(table).findByText('Runs as personal@example.com')).toBeInTheDocument();
    expect(within(table).getByText('Runs as Host default login')).toBeInTheDocument();
    expect(within(table).getByText('Lost because: Another login has more remaining allowance.')).toBeInTheDocument();
    expect(within(table).getByText(/login is signed out, expired, unreachable or missing/)).toBeInTheDocument();
  });

  it('shows the target preview explanation and the runner-up for a pending mission', async () => {
    vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(base));
    vi.mocked(previewCaptainSelection).mockResolvedValue({
      missionId: 'msn_one', mode: 'Enforce', strategy: 'MostRemainingAllowance', reasonCode: 'SelectedForHeadroom', evaluatedUtc: '2026-11-28T12:05:00Z',
      actualCaptainId: 'cpt_one', runnerUpCaptainId: 'cpt_two', target: { kind: 'Login', loginId: 'rlg_found' }, targetSource: 'Mission',
      effectiveStrategy: 'FirstAvailable', strategySource: 'Server', selectedLoginId: 'rlg_found',
      candidates: page([{ captainId: 'cpt_two', captainName: 'claude-2', captainAvailable: true, rank: 2, band: 'Constrained', reasonCode: 'SufficientHeadroom', canSelect: true, actualSelection: false, hypotheticalSelection: false }]),
    });
    mount('Pending');
    fireEvent.click(await screen.findByRole('button', { name: /^Preview/ }));
    expect(await screen.findByText('Runner-up: claude-2')).toBeInTheDocument();
    expect(await screen.findByText('Any captain on foundation@example.org')).toBeInTheDocument();
    expect(screen.getByText('from the server setting')).toBeInTheDocument();
  });

  describe('account in the captain name', () => {
    const named = 'Claude Code (personal@example.com)';
    const decision: CaptainSelectionDecisionView = { ...explained, selectedCaptainName: named, selectedLoginId: 'rlg_personal' };

    it.each([true, false])('drops the email when Runs as shows the login (captain available: %s)', async (available) => {
      vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...decision, selectedCaptainAvailable: available, target: { kind: 'Captain', captainId: 'cpt_one' } }));
      mount();
      const name = await screen.findByText('Claude Code');
      expect(name).toHaveAttribute('title', named);
      if (available) expect(name).toHaveAttribute('href', '/captains/cpt_one');
      expect(screen.getByRole('link', { name: 'personal@example.com' })).toHaveAttribute('href', '/captains/logins/rlg_personal');
      expect(screen.getByText('Captain Claude Code')).toBeInTheDocument();
      expect(screen.queryByText(named)).toBeNull();
    });

    it('keeps the full name when the login is not shown', async () => {
      vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...base, selectedCaptainName: named }));
      const { unmount } = mount();
      expect(await screen.findByRole('link', { name: named })).toBeInTheDocument();
      expect(screen.queryByText('Runs as')).toBeNull();
      unmount();
      // An unreadable login shows only its id, so the email in the name is still the only account on the card.
      vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...decision, selectedLoginId: 'rlg_gone' }));
      mount();
      expect(await screen.findByRole('link', { name: 'rlg_gone' })).toBeInTheDocument();
      expect(screen.getByRole('link', { name: named })).toBeInTheDocument();
    });

    it('keeps a suffix that is not an account', async () => {
      vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf({ ...decision, selectedCaptainName: 'Claude Code (fast)' }));
      mount();
      expect(await screen.findByRole('link', { name: 'personal@example.com' })).toBeInTheDocument();
      expect(screen.getByRole('link', { name: 'Claude Code (fast)' })).toBeInTheDocument();
    });

    it('applies the same rule to each comparison row', async () => {
      const row = { captainAvailable: true, rank: 1, band: 'Comfortable', reasonCode: 'SufficientHeadroom', canSelect: true, actualSelection: false, hypotheticalSelection: false } as const;
      vi.mocked(getCaptainSelection).mockResolvedValue(summaryOf(base));
      vi.mocked(getCaptainSelectionDecision).mockResolvedValue({
        decision: base,
        policy: { reservePercent: 10, perAttemptReservationPercent: 2 } as CaptainSelectionDecisionDetail['policy'],
        candidates: page([
          { ...row, captainId: 'cpt_a', captainName: named, loginId: 'rlg_personal' },
          { ...row, captainId: 'cpt_b', captainName: 'Gone (personal@example.com)', captainAvailable: false, loginId: 'rlg_personal' },
          { ...row, captainId: 'cpt_c', captainName: 'Codex (old@example.com)' },
          { ...row, captainId: 'cpt_d', captainName: 'Codex (host@example.com)', loginId: null },
          { ...row, captainId: 'cpt_e', captainName: 'Claude Code (fast)', loginId: 'rlg_personal' },
        ]),
        executionEvents: page([]),
      });
      mount();
      fireEvent.click(await screen.findByRole('button', { name: /Compare/ }));
      const table = await screen.findByRole('table', { name: /comparison/i });
      const link = await within(table).findByRole('link', { name: 'Claude Code' });
      expect(link).toHaveAttribute('href', '/captains/cpt_a');
      expect(link).toHaveAttribute('title', named);
      expect(within(table).getByText('Gone')).toBeInTheDocument();
      expect(within(table).getAllByText('Runs as personal@example.com')).toHaveLength(3);
      for (const kept of ['Codex (old@example.com)', 'Codex (host@example.com)', 'Claude Code (fast)']) {
        expect(within(table).getByRole('link', { name: kept })).toBeInTheDocument();
      }
    });
  });
});
