import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import LoginStatusBadge from './LoginStatusBadge';
import LoginUsageBars from './LoginUsageBars';
import LoginIdentity from './LoginIdentity';
import { loginUsageHeadline, usageSummaryHeadline } from '../../lib/runtimeLogins';
import type { UsageSnapshotView } from 'armada-ai-client/types/models';

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  return {
    useLocale: () => ({
      t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
      locale: 'en',
      formatDateTime: (v: string | null | undefined) => (v ? `at(${v})` : ''),
      formatRelativeTime: (v: string | null | undefined) => (v ? `ago(${v})` : ''),
    }),
  };
});

function snap(windows: UsageSnapshotView['windows'], stale = false): UsageSnapshotView {
  return {
    id: 'uss_1', tenantId: null, hostId: null, harborId: null, runtime: 'ClaudeCode', provider: null, accountKey: null, captainIds: [],
    capturedUtc: '2026-11-28T10:00:00Z', status: 'Ok', errorCode: null, windows, stale, observedUtc: null,
    requestedIntervalSeconds: 300, effectiveIntervalSeconds: 300, capabilityReason: null,
  };
}

const w = (name: string, usedPercent: number | null) => ({ name, usedPercent, used: null, limit: null, unit: null, windowMinutes: null, resetsUtc: '2026-11-28T15:00:00Z', model: null, scope: null, coverageNote: null });

describe('LoginStatusBadge', () => {
  it('shows the status as words, not only color', () => {
    render(<LoginStatusBadge status="SignedOut" />);
    expect(screen.getByText('Signed out')).toHaveClass('login-status-danger');
    expect(screen.getByText('Signed out')).toHaveAttribute('title', expect.stringMatching(/sign-in command/));
  });

  it('adds Inactive for a drained login and uses a detail tooltip when given', () => {
    render(<LoginStatusBadge status="SignedIn" active={false} title="probe said ok" />);
    expect(screen.getByText('Signed in')).toHaveAttribute('title', 'probe said ok');
    expect(screen.getByText('Inactive')).toBeInTheDocument();
  });
});

describe('LoginUsageBars', () => {
  it('shows both windows on one scale with remaining percent, level words and freshness', () => {
    render(<LoginUsageBars headline={loginUsageHeadline([snap([w('five_hour', 38), w('seven_day', 92)])])} />);
    const bars = screen.getAllByRole('progressbar');
    expect(bars).toHaveLength(2);
    expect(bars[0]).toHaveAttribute('aria-valuenow', '38');
    expect(bars[0]).toHaveAttribute('aria-valuetext', expect.stringContaining('62% left'));
    expect(screen.getByText('62% left')).toBeInTheDocument();
    expect(screen.getByText(/Near limit/)).toBeInTheDocument();
    expect(screen.getByText('Checked ago(2026-11-28T10:00:00Z)')).toBeInTheDocument();
    expect(screen.getAllByText(/Resets at/)).toHaveLength(2);
  });

  it('shows unknown windows as unknown, never zero', () => {
    render(<LoginUsageBars headline={loginUsageHeadline([snap([w('five_hour', null)])])} compact />);
    expect(screen.queryAllByRole('progressbar')).toHaveLength(0);
    expect(screen.getAllByText('Unknown')).toHaveLength(2);
  });

  it('has loading, failed, empty and API key states', () => {
    const { rerender } = render(<LoginUsageBars headline={null} loading />);
    expect(screen.getByText('Loading usage...')).toBeInTheDocument();
    rerender(<LoginUsageBars headline={null} failed />);
    expect(screen.getByText('Usage could not be loaded')).toBeInTheDocument();
    rerender(<LoginUsageBars headline={loginUsageHeadline([])} />);
    expect(screen.getByText('No usage yet')).toBeInTheDocument();
    rerender(<LoginUsageBars headline={loginUsageHeadline([], 'ApiKey')} />);
    expect(screen.getByText('API key: no plan limits')).toBeInTheDocument();
  });

  it('marks a stale snapshot', () => {
    render(<LoginUsageBars headline={loginUsageHeadline([snap([w('five_hour', 10)], true)])} />);
    expect(screen.getByText(/Stale, checked/)).toBeInTheDocument();
  });
});

describe('LoginIdentity', () => {
  it('makes the account the prominent text, with copy and the name under it', () => {
    render(<MemoryRouter><LoginIdentity login={{ id: 'rlg_1', name: 'Personal', accountEmail: 'personal@example.com' }} link detail="Claude Code" /></MemoryRouter>);
    expect(screen.getByRole('link', { name: 'personal@example.com' })).toHaveAttribute('href', '/captains/logins/rlg_1');
    expect(screen.getByRole('button', { name: 'Copy account' })).toBeInTheDocument();
    expect(screen.getByText('Personal · Claude Code')).toBeInTheDocument();
  });

  it('falls back to the name without an email', () => {
    render(<LoginIdentity login={{ id: 'rlg_1', name: 'Personal', accountEmail: null }} />);
    expect(screen.getByText('Personal')).toHaveClass('login-identity-account');
    expect(screen.queryByRole('button')).toBeNull();
  });
});

describe('LoginUsageBars with model groups', () => {
  const g = (name: string, usedPercent: number | null, windowMinutes: number) => ({ ...w(name, usedPercent), windowMinutes });
  const windows = [g('gemini-weekly', 30, 10080), g('gemini-5h', 75, 300), g('3p-weekly', 100, 10080), g('3p-5h', null, 300)];

  it('shows the pair of each group under its name and never mixes two weekly windows', () => {
    render(<LoginUsageBars headline={loginUsageHeadline([snap(windows)])} />);
    expect(screen.getByText('Gemini Models')).toBeInTheDocument();
    expect(screen.getByText('Claude and GPT models')).toBeInTheDocument();
    expect(screen.getByRole('progressbar', { name: 'Weekly (Gemini Models) usage' })).toHaveAttribute('aria-valuenow', '30');
    expect(screen.getByRole('progressbar', { name: '5-hour (Gemini Models) usage' })).toHaveAttribute('aria-valuenow', '75');
    expect(screen.getByRole('progressbar', { name: 'Weekly (Claude and GPT models) usage' })).toHaveAttribute('aria-valuenow', '100');
    expect(screen.getAllByText('Unknown')).toHaveLength(1);
  });

  it('draws the same bars from the compact summary of the login list, and the fullest window stands for the login', () => {
    const headline = usageSummaryHeadline({
      fiveHourUsedPercent: 75, weeklyUsedPercent: 100, status: 'Ok', snapshotCount: 1,
      groups: [{ key: 'gemini', name: 'Gemini Models', fiveHourUsedPercent: 75, weeklyUsedPercent: 30 }, { key: '3p', name: 'Claude and GPT models', weeklyUsedPercent: 100 }],
    });
    render(<LoginUsageBars headline={headline} compact />);
    expect(screen.getAllByRole('progressbar')).toHaveLength(3);
    expect(screen.getByRole('progressbar', { name: 'Weekly (Claude and GPT models) usage' })).toHaveAttribute('aria-valuenow', '100');
    const live = loginUsageHeadline([snap(windows)]);
    expect([live.fiveHour?.name, live.weekly?.name]).toEqual(['gemini-5h', '3p-weekly']);
  });

  it('adds no group heading for an account without groups', () => {
    expect(loginUsageHeadline([snap([w('five_hour', 1)])])).not.toHaveProperty('groups');
  });
});
