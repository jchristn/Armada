import { useState } from 'react';
import { fireEvent, render, screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import PersonaPriorityEditor from './PersonaPriorityEditor';
import { personaRoutingForm, type PersonaRoutingForm } from '../../lib/personaPriorities';

function page<T>(objects: T[]) {
  return { success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: objects.length, totalMs: 0, objects };
}

vi.mock('../../api/client', () => ({
  enumerateModelEndpoints: vi.fn(async () => page([])),
  listCaptains: vi.fn(async () => page([
    { id: 'cpt_a', name: 'claude-a', runtime: 'ClaudeCode', model: null, tier: null, active: true, loginId: 'rlg_personal' },
    { id: 'cpt_b', name: 'claude-b', runtime: 'ClaudeCode', model: null, tier: null, active: true, loginId: 'rlg_work' },
    { id: 'cpt_c', name: 'codex-a', runtime: 'Codex', model: null, tier: null, active: true, loginId: null },
  ])),
  listRuntimeLogins: vi.fn(async () => page([
    { id: 'rlg_personal', name: 'Personal', runtime: 'ClaudeCode', accountEmail: 'personal@example.com', status: 'SignedIn', active: true },
    { id: 'rlg_work', name: 'Work', runtime: 'ClaudeCode', accountEmail: 'work@example.net', status: 'SignedIn', active: true },
    { id: 'rlg_codex', name: 'Codex A', runtime: 'Codex', accountEmail: 'codex-a@example.com', status: 'SignedIn', active: true },
  ])),
  listHarbors: vi.fn(async () => []),
}));

vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => ({ t: (text: string, params?: Record<string, unknown>) => text.replace(/\{\{(\w+)\}\}/g, (_, k) => String(params?.[k] ?? '')) }),
}));

function Harness({ initial }: { initial: PersonaRoutingForm }) {
  const [value, setValue] = useState(initial);
  return <><PersonaPriorityEditor value={value} onChange={setValue} /><output data-testid="payload">{JSON.stringify(value)}</output></>;
}
const payload = (): PersonaRoutingForm => JSON.parse(screen.getByTestId('payload').textContent!);

describe('Persona priority editor captain and login matchers', () => {
  it('offers captains and logins of the row runtime and saves the chosen ones', async () => {
    render(<Harness initial={personaRoutingForm({ captainPriorities: [{ runtime: 'ClaudeCode' }] })} />);
    const login = await screen.findByRole('option', { name: 'personal@example.com (Claude Code)' });
    const loginSelect = login.closest('select')!;
    expect(within(loginSelect).queryByRole('option', { name: /codex-a@example.com/ })).toBeNull();
    fireEvent.change(loginSelect, { target: { value: 'rlg_work' } });
    expect(payload().captainPriorities[0]).toEqual({ runtime: 'ClaudeCode', loginId: 'rlg_work' });
    const captainSelect = screen.getByLabelText('Captain');
    expect(within(captainSelect).queryByRole('option', { name: /codex-a/ })).toBeNull();
    fireEvent.change(captainSelect, { target: { value: 'cpt_b' } });
    expect(payload().captainPriorities[0]).toEqual({ runtime: 'ClaudeCode', loginId: 'rlg_work', captainId: 'cpt_b' });
    fireEvent.change(screen.getByLabelText('Login'), { target: { value: '' } });
    expect(payload().captainPriorities[0].loginId).toBeNull();
  });

  it('shows how many captains each row matches now and warns when it matches none', async () => {
    render(<Harness initial={personaRoutingForm({ captainPriorities: [{ runtime: 'ClaudeCode' }, { loginId: 'rlg_codex' }] })} />);
    expect(await screen.findByText('Captains matching now: 2')).toBeInTheDocument();
    expect(screen.getByText('Matches no captain today')).toHaveClass('priority-matches-none');
  });

  it('edits the persona selection strategy, with Server setting as null', async () => {
    render(<Harness initial={personaRoutingForm({ captainPriorities: [], selectionStrategy: 'FirstAvailable' })} />);
    const select = screen.getByLabelText('Selection strategy');
    expect(select).toHaveValue('FirstAvailable');
    fireEvent.change(select, { target: { value: 'MostRemainingAllowance' } });
    expect(payload().selectionStrategy).toBe('MostRemainingAllowance');
    fireEvent.change(select, { target: { value: '' } });
    expect(payload().selectionStrategy).toBeNull();
    expect(within(select).getByRole('option', { name: 'Lowest usage' })).toBeInTheDocument();
  });
});
