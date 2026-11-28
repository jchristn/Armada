import { act, fireEvent, render, screen, within } from '@testing-library/react';
import { useState } from 'react';
import { MemoryRouter } from 'react-router-dom';
import CaptainTargetPicker from './CaptainTargetPicker';
import { ApiError, previewCaptainTargetSelection } from '../../api/client';
import { STRICT_TOOLTIP, emptyTargetDraft, type CaptainTargetDraft } from '../../lib/captainTarget';
import type { Captain, CaptainSelectionPreview, RuntimeLogin } from '../../types/models';

vi.mock('../../api/client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('../../api/client')>()),
  listCaptains: vi.fn(async () => ({ success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: 0, totalMs: 1, objects: [] })),
  listRuntimeLogins: vi.fn(async () => ({ success: true, pageNumber: 1, pageSize: 1000, totalPages: 1, totalRecords: 0, totalMs: 1, objects: [] })),
  listHarbors: vi.fn(async () => [{ id: 'hbr_1', name: 'studio-mac' }]),
  previewCaptainTargetSelection: vi.fn(),
}));

vi.mock('../../context/LocaleContext', async () => {
  const { translateTemplate } = await import('../../i18n/runtime');
  return {
    useLocale: () => ({
      t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
      locale: 'en',
      formatDateTime: (v: string | null | undefined) => v ?? '',
      formatRelativeTime: (v: string | null | undefined) => v ?? '',
    }),
  };
});

const captains = [
  { id: 'cpt_a', name: 'claude-1', runtime: 'ClaudeCode', loginId: 'rlg_p', login: { id: 'rlg_p', name: 'Personal', runtime: 'ClaudeCode', hostName: 'Admiral', mode: 'ConfigDirectory', accountEmail: 'personal@example.com', status: 'SignedIn', active: true } },
  { id: 'cpt_b', name: 'claude-2', runtime: 'ClaudeCode', loginId: null, login: null },
] as unknown as Captain[];
const logins = [
  { id: 'rlg_p', name: 'Personal', runtime: 'ClaudeCode', harborId: null, accountEmail: 'personal@example.com', status: 'SignedIn', active: true },
  { id: 'rlg_f', name: 'Foundation', runtime: 'ClaudeCode', harborId: 'hbr_1', accountEmail: 'foundation@example.org', status: 'SignedOut', active: true },
] as unknown as RuntimeLogin[];

function preview(extra: Partial<CaptainSelectionPreview>): CaptainSelectionPreview {
  return { missionId: '', mode: 'Enforce', strategy: 'MostRemainingAllowance', evaluatedUtc: '', reasonCode: 'SelectedForHeadroom', candidates: { success: true, pageNumber: 1, pageSize: 5, totalPages: 1, totalRecords: 0, totalMs: 0, objects: [] }, ...extra };
}

let lastDraft: CaptainTargetDraft = emptyTargetDraft();
function Harness({ initial = emptyTargetDraft() }: { initial?: CaptainTargetDraft }) {
  const [draft, setDraft] = useState(initial);
  lastDraft = draft;
  return <MemoryRouter><CaptainTargetPicker idPrefix="t" value={draft} onChange={setDraft} captains={captains} logins={logins} persona="Worker" vesselId="vsl_1" /></MemoryRouter>;
}

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true });
  vi.mocked(previewCaptainTargetSelection).mockReset();
});
afterEach(() => vi.useRealTimers());

async function flushPreview() {
  await act(async () => { vi.advanceTimersByTime(500); });
  await act(async () => { await Promise.resolve(); });
}

describe('CaptainTargetPicker', () => {
  it('offers the five modes in a keyboard radio group, Automatic first and selected', () => {
    render(<Harness />);
    const group = screen.getByRole('radiogroup');
    const radios = within(group).getAllByRole('radio');
    expect(radios.map((r) => (r.closest('label') as HTMLElement).textContent)).toEqual(['Automatic', 'This captain', 'Any captain on a login', 'Any captain of a runtime', 'Lowest usage of a runtime']);
    expect(radios[0]).toBeChecked();
    expect(screen.getByText(/persona's priorities and the usual routing/)).toBeInTheDocument();
    expect(screen.queryByRole('checkbox', { name: 'Strict' })).toBeNull();
    expect(previewCaptainTargetSelection).not.toHaveBeenCalled();
  });

  it('turns Strict on by default for the login and runtime modes, off for a captain, and explains it', () => {
    render(<Harness />);
    fireEvent.click(screen.getByLabelText('Any captain on a login'));
    expect(screen.getByRole('checkbox', { name: 'Strict' })).toBeChecked();
    expect(screen.getByText('Waits for a match')).toBeInTheDocument();
    expect(screen.getByRole('img', { name: STRICT_TOOLTIP })).toHaveAttribute('title', STRICT_TOOLTIP);
    fireEvent.click(screen.getByLabelText('Lowest usage of a runtime'));
    expect(screen.getByRole('checkbox', { name: 'Strict' })).toBeChecked();
    fireEvent.click(screen.getByLabelText('Any captain of a runtime'));
    expect(screen.getByRole('checkbox', { name: 'Strict' })).toBeChecked();
    fireEvent.click(screen.getByRole('checkbox', { name: 'Strict' }));
    expect(screen.getByText('May fall back to other captains')).toBeInTheDocument();
    fireEvent.click(screen.getByLabelText('This captain'));
    expect(screen.getByRole('checkbox', { name: 'Strict' })).not.toBeChecked();
  });

  it('shows the fields each mode needs, with logins and captains labelled by account', () => {
    render(<Harness />);
    fireEvent.click(screen.getByLabelText('This captain'));
    expect(screen.getByRole('option', { name: 'claude-1 (Claude Code) - personal@example.com (Signed in)' })).toBeInTheDocument();
    expect(screen.getByRole('option', { name: 'claude-2 (Claude Code) - Host default login' })).toBeInTheDocument();
    fireEvent.click(screen.getByLabelText('Any captain on a login'));
    expect(screen.getByRole('option', { name: 'foundation@example.org (Claude Code, hbr_1) - Signed out' })).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Login', { selector: 'select' }), { target: { value: 'rlg_f' } });
    expect(lastDraft).toMatchObject({ mode: 'login', loginId: 'rlg_f', strict: true });
    fireEvent.click(screen.getByLabelText('Lowest usage of a runtime'));
    expect(screen.getByLabelText('Captain runtime', { selector: 'select' })).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText('Model (optional)'), { target: { value: 'opus' } });
    expect(lastDraft).toMatchObject({ mode: 'lowestUsage', model: 'opus' });
  });

  it('previews who would run it, with login, remaining allowance, band and runner-up', async () => {
    vi.mocked(previewCaptainTargetSelection).mockResolvedValue(preview({ actualCaptainId: 'cpt_a', runnerUpCaptainId: 'cpt_b', selectedLoginId: 'rlg_p', selectedBand: 'Comfortable', selectedAvailablePercent: 62 }));
    render(<Harness initial={{ ...emptyTargetDraft('lowestUsage'), runtime: 'ClaudeCode' }} />);
    expect(screen.getByText('Checking who would run it...')).toBeInTheDocument();
    await flushPreview();
    expect(previewCaptainTargetSelection).toHaveBeenCalledWith(
      { target: { kind: 'Runtime', runtime: 'ClaudeCode', strategy: 'MostRemainingAllowance', strict: true }, persona: 'Worker', vesselId: 'vsl_1', pageSize: 5 },
      expect.any(AbortSignal),
    );
    const area = document.querySelector('.target-picker-preview') as HTMLElement;
    expect(area).toHaveTextContent('Will run on Claude Code, claude-1 as personal@example.com (62% of the limit left)');
    expect(area).toHaveTextContent('Plenty left');
    expect(area).toHaveTextContent('Runner-up: claude-2');
  });

  it('explains a blocked preview with a link to fix it', async () => {
    vi.mocked(previewCaptainTargetSelection).mockResolvedValue(preview({ reasonCode: 'LoginSignedOut' }));
    render(<Harness initial={{ ...emptyTargetDraft('login'), loginId: 'rlg_f' }} />);
    await flushPreview();
    expect(screen.getByText('Would wait:')).toBeInTheDocument();
    expect(screen.getByText(/signed out, expired, unreachable or missing/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open Logins' })).toHaveAttribute('href', '/captains?tab=logins');
  });

  it('says the preview is unavailable on a 503 and on other errors, in the same reserved area', async () => {
    vi.mocked(previewCaptainTargetSelection).mockRejectedValue(new ApiError('down', 503, null));
    const { unmount } = render(<Harness initial={{ ...emptyTargetDraft('runtime'), runtime: 'Codex' }} />);
    await flushPreview();
    expect(screen.getByText(/Preview unavailable on this server/)).toBeInTheDocument();
    expect(document.querySelector('.target-picker-preview')).toHaveAttribute('data-status', 'unavailable');
    unmount();
    vi.mocked(previewCaptainTargetSelection).mockRejectedValue(new Error('boom'));
    render(<Harness initial={{ ...emptyTargetDraft('runtime'), runtime: 'Codex' }} />);
    await flushPreview();
    expect(screen.getByText(/Preview unavailable right now/)).toBeInTheDocument();
  });

  it('keeps one preview container across states so the form does not shift', async () => {
    vi.mocked(previewCaptainTargetSelection).mockResolvedValue(preview({ actualCaptainId: 'cpt_b' }));
    render(<Harness />);
    fireEvent.click(screen.getByLabelText('Any captain of a runtime'));
    const area = document.querySelector('.target-picker-preview');
    expect(area).toHaveAttribute('data-status', 'idle');
    expect(area).toHaveTextContent('Choose who runs it to see where it will run.');
    fireEvent.change(screen.getByLabelText('Captain runtime', { selector: 'select' }), { target: { value: 'ClaudeCode' } });
    await flushPreview();
    expect(document.querySelector('.target-picker-preview')).toBe(area);
    expect(area).toHaveTextContent('Will run on Claude Code, claude-2');
  });

  it('shows the field error only after a submit attempt', () => {
    const { rerender } = render(<MemoryRouter><CaptainTargetPicker idPrefix="x" value={emptyTargetDraft('captain')} onChange={() => undefined} captains={captains} logins={logins} /></MemoryRouter>);
    expect(screen.queryByRole('alert')).toBeNull();
    rerender(<MemoryRouter><CaptainTargetPicker idPrefix="x" value={emptyTargetDraft('captain')} onChange={() => undefined} captains={captains} logins={logins} showValidation /></MemoryRouter>);
    expect(screen.getByRole('alert')).toHaveTextContent('Choose a captain.');
  });
});
