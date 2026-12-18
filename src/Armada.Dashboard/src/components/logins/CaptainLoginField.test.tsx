import { useState } from 'react';
import { fireEvent, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import CaptainLoginField from './CaptainLoginField';
import { captainLoginGroups, otherHostLogins } from '../../lib/captainLogins';
import type { RuntimeLogin } from 'armada-ai-client/types/models';

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  return { useLocale: () => ({ t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params) }) };
});

const t = (s: string) => s;

function login(id: string, over: Partial<RuntimeLogin> = {}): RuntimeLogin {
  return {
    id, name: id, runtime: 'ClaudeCode', harborId: null, hostPlatform: 'MacOs', mode: 'ConfigDirectory', hasApiKey: false,
    accountEmail: `${id}@example.com`, status: 'SignedIn', active: true, createdUtc: '', lastUpdateUtc: '', ...over,
  };
}

const logins = [
  login('personal'),
  login('work', { accountEmail: 'work@example.net', status: 'SignedOut' }),
  login('studio', { harborId: 'hbr_1', accountEmail: 'foundation@example.org' }),
  login('codex-a', { runtime: 'Codex' }),
];
const harbors = [{ id: 'hbr_1', name: 'studio-mac' }];

function Harness({ runtime = 'ClaudeCode', initial = '', error }: { runtime?: string; initial?: string; error?: string }) {
  const [value, setValue] = useState(initial);
  return (
    <MemoryRouter>
      <CaptainLoginField runtime={runtime} value={value} onChange={setValue} logins={logins} harbors={harbors} error={error} />
      <output data-testid="value">{value}</output>
    </MemoryRouter>
  );
}

describe('captainLoginGroups', () => {
  it('groups the runtime logins by host, Admiral host first', () => {
    const groups = captainLoginGroups(logins, 'ClaudeCode', harbors, t);
    expect(groups.map((g) => g.label)).toEqual(['Admiral host', 'studio-mac']);
    expect(groups[0].logins.map((l) => l.id)).toEqual(['personal', 'work']);
    expect(groups[1].logins.map((l) => l.id)).toEqual(['studio']);
  });

  it('keeps only the pinned host when one is given, and nothing for a runtime without logins', () => {
    expect(captainLoginGroups(logins, 'ClaudeCode', harbors, t, 'hbr_1').map((g) => g.harborId)).toEqual(['hbr_1']);
    expect(captainLoginGroups(logins, 'ClaudeCode', harbors, t, '').map((g) => g.harborId)).toEqual(['']);
    expect(captainLoginGroups(logins, 'Gemini', harbors, t)).toEqual([]);
  });
});

describe('CaptainLoginField', () => {
  it('shows logins on another host as disabled with their host when the captain is pinned to a host', () => {
    expect(otherHostLogins(logins, 'ClaudeCode', 'hbr_1').map((l) => l.id)).toEqual(['personal', 'work']);
    expect(otherHostLogins(logins, 'ClaudeCode', undefined)).toEqual([]);
    render(<MemoryRouter><CaptainLoginField runtime="ClaudeCode" value="" onChange={() => {}} logins={logins} harbors={harbors} harborId="hbr_1" /></MemoryRouter>);
    const select = screen.getByLabelText('Login');
    const studio = within(select).getByRole('option', { name: /foundation@example.org/ });
    expect(studio).not.toBeDisabled();
    const personal = within(select).getByRole('option', { name: /personal@example.com: Admiral host/ });
    expect(personal).toBeDisabled();
    expect(screen.getByText(/Logins on other hosts are shown but cannot be chosen/)).toBeInTheDocument();
  });

  it('offers the host default first and only logins of the runtime, grouped by host', () => {
    render(<Harness />);
    const select = screen.getByLabelText('Login');
    const options = within(select).getAllByRole('option').map((o) => o.textContent);
    expect(options[0]).toBe('Host default login');
    expect(options.some((o) => o?.includes('personal@example.com'))).toBe(true);
    expect(options.some((o) => o?.includes('foundation@example.org'))).toBe(true);
    expect(options.some((o) => o?.includes('codex-a'))).toBe(false);
    expect(select.querySelectorAll('optgroup')).toHaveLength(2);
  });

  it('shows the chosen login status and returns to the host default', () => {
    render(<Harness />);
    fireEvent.change(screen.getByLabelText('Login'), { target: { value: 'personal' } });
    expect(screen.getByTestId('value')).toHaveTextContent('personal');
    expect(screen.getByText('Signed in')).toBeInTheDocument();
    expect(screen.queryByText('Fix the login')).toBeNull();
    fireEvent.change(screen.getByLabelText('Login'), { target: { value: '' } });
    expect(screen.getByTestId('value')).toHaveTextContent('');
  });

  it('warns with a fix link when the chosen login keeps captains waiting', () => {
    render(<Harness initial="work" />);
    expect(screen.getByText(/Captains on this login wait/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Fix the login' })).toHaveAttribute('href', '/captains/logins/work');
  });

  it('shows a server mismatch error at the field', () => {
    render(<Harness error="The login is on another host." />);
    expect(screen.getByRole('alert')).toHaveTextContent('The login is on another host.');
    expect(screen.getByLabelText('Login')).toHaveAttribute('aria-invalid', 'true');
  });

  it('keeps a stored login of another runtime visible instead of dropping it', () => {
    render(<Harness initial="codex-a" />);
    expect(screen.getByRole('option', { name: /different runtime or host/ })).toBeInTheDocument();
  });

  it('says when the runtime has no logins and renders nothing for API Endpoint captains', () => {
    const { rerender } = render(<Harness runtime="Gemini" />);
    expect(screen.getByText(/No Gemini logins yet/)).toBeInTheDocument();
    rerender(<Harness runtime="ApiEndpoint" />);
    expect(screen.queryByLabelText('Login')).toBeNull();
  });
});
