import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import catalogSource from '../../test/catalogSource';
import componentSource from './ExecutiveSettings.tsx?raw';
import ExecutiveSettings, { ASK_DEFAULTS } from './ExecutiveSettings';
import { updateSettings } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import type { I18nCatalog } from '../../i18n/runtime';
import type { ExecutiveSettingsData } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({
  updateSettings: vi.fn(),
  enumerateModelEndpoints: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
  listCaptains: vi.fn(async () => ({ objects: [], totalRecords: 0 })),
  previewEmployeePriorities: vi.fn(() => new Promise(() => {})),
}));
vi.mock('../../lib/useRuntimeLoginOptions', () => ({ useRuntimeLoginOptions: () => ({ logins: [] }) }));

const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
  formatDateTime: (v: string | null | undefined) => v ?? '',
  formatRelativeTime: (v: string | null | undefined) => v ?? '',
};

vi.mock('../../context/LocaleContext', () => ({
  useLocale: () => localeValue,
}));

const SERVER: ExecutiveSettingsData = {
  historyTurns: 30,
  trackerIntervalSeconds: 10,
  narrateMilestones: true,
  reportResultsOnCompletion: true,
  narrationTimeoutSeconds: 45,
  turnTimeoutMinutes: 20,
};

describe('ExecutiveSettings', () => {
  beforeEach(() => {
    vi.mocked(updateSettings).mockReset();
  });

  it('shows the server values and saves the whole group', async () => {
    const saved = { executives: { ...SERVER, reportResultsOnCompletion: false, historyTurns: 50 } };
    vi.mocked(updateSettings).mockResolvedValue(saved);
    const onSaved = vi.fn();
    const notify = vi.fn();
    render(<ExecutiveSettings executives={SERVER} locked={false} onSaved={onSaved} notify={notify} />);

    const report = screen.getByLabelText('Report results when work finishes') as HTMLInputElement;
    expect(report.checked).toBe(true);
    expect((screen.getByLabelText('Conversation history (messages)') as HTMLInputElement).value).toBe('30');
    expect(screen.queryByLabelText(/auto-approve/i)).toBeNull();
    const save = screen.getByRole('button', { name: 'Save Executive Settings' });
    expect(save).toBeDisabled();

    fireEvent.click(report);
    fireEvent.change(screen.getByLabelText('Conversation history (messages)'), { target: { value: '50' } });
    expect(save).toBeEnabled();
    fireEvent.click(save);

    await waitFor(() => expect(updateSettings).toHaveBeenCalledTimes(1));
    expect(updateSettings).toHaveBeenCalledWith({
      executives: {
        historyTurns: 50,
        trackerIntervalSeconds: 10,
        narrateMilestones: true,
        reportResultsOnCompletion: false,
        narrationTimeoutSeconds: 45,
        turnTimeoutMinutes: 20,
        captainPriorities: [],
        priorityExhaustion: 'Wait',
      },
    });
    await waitFor(() => expect(onSaved).toHaveBeenCalledWith(saved));
    expect(notify).toHaveBeenCalledWith('success', 'Executive settings saved and applied.');
  });

  it('blocks saving an out-of-range value and explains that field\'s range', () => {
    render(<ExecutiveSettings executives={SERVER} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    fireEvent.change(screen.getByLabelText('Turn timeout (minutes)'), { target: { value: '121' } });
    expect(screen.getByRole('button', { name: 'Save Executive Settings' })).toBeDisabled();
    expect(screen.getByText('Must be a whole number from 1 to 120.')).toBeInTheDocument();
    expect(screen.getByLabelText('Turn timeout (minutes)')).toHaveAttribute('aria-invalid', 'true');
  });

  it('falls back to the defaults when the server omits the group and still saves the full object', async () => {
    vi.mocked(updateSettings).mockResolvedValue({});
    render(<ExecutiveSettings executives={undefined} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    expect((screen.getByLabelText('Narrate milestones') as HTMLInputElement).checked).toBe(true);
    fireEvent.click(screen.getByLabelText('Narrate milestones'));
    fireEvent.click(screen.getByRole('button', { name: 'Save Executive Settings' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledWith({ executives: { ...ASK_DEFAULTS, narrateMilestones: false } }));
  });

  it('edits the captains for conversations and disputes in order and saves them', async () => {
    vi.mocked(updateSettings).mockResolvedValue({});
    const source: ExecutiveSettingsData = { ...SERVER, captainPriorities: [{ runtime: 'Codex' }, { runtime: 'ClaudeCode' }], priorityExhaustion: 'Wait' };
    render(<ExecutiveSettings executives={source} captainsWarning="nobody" locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    expect(screen.getByText('Captains for conversations and disputes')).toBeInTheDocument();
    expect(screen.getByText(/Used when neither the conversation nor the employee names one\. Does not affect missions\./)).toBeInTheDocument();
    expect(screen.getByText(/No active captain matches this list/)).toBeInTheDocument();
    // Only an employee has an availability policy and a selection strategy.
    expect(screen.queryByText('When a priority is unavailable')).not.toBeInTheDocument();
    expect(screen.queryByLabelText('Selection strategy')).not.toBeInTheDocument();

    fireEvent.click(screen.getAllByLabelText('Move down')[0]);
    fireEvent.change(screen.getByLabelText('When all priorities are unavailable'), { target: { value: 'UseEligibleCaptain' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save Executive Settings' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledWith({
      executives: { ...SERVER, captainPriorities: [{ runtime: 'ClaudeCode' }, { runtime: 'Codex' }], priorityExhaustion: 'UseEligibleCaptain' },
    }));
  });

  it('blocks saving an entry that matches on nothing', () => {
    render(<ExecutiveSettings executives={{ ...SERVER, captainPriorities: [{ runtime: 'Codex' }] }} locked={false} onSaved={vi.fn()} notify={vi.fn()} />);
    fireEvent.change(screen.getByLabelText('Runtime'), { target: { value: '' } });
    expect(screen.getByRole('alert')).toHaveTextContent('Each priority needs at least one matching field.');
    expect(screen.getByRole('button', { name: 'Save Executive Settings' })).toBeDisabled();
  });

  it('disables editing when locked', () => {
    render(<ExecutiveSettings executives={SERVER} locked onSaved={vi.fn()} notify={vi.fn()} />);
    expect(screen.getByLabelText('Report results when work finishes')).toBeDisabled();
    expect(screen.getByLabelText('Work tracking interval (seconds)')).toBeDisabled();
  });
});

describe('ask settings i18n', () => {
  it('translates the texts of the captains for conversations in every non-English locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    for (const meta of catalog.supportedLocales.filter((l) => l.code !== catalog.defaultLocale)) {
      for (const key of ['Captains for conversations and disputes', 'Used when neither the conversation nor the employee names one. Does not affect missions.', 'Wait keeps the turn waiting and never uses another captain. Use any eligible captain tries the others after the listed ones.', 'Open the server setting']) {
        expect(catalog.locales[meta.code]?.phrases?.[key], `${meta.code}: ${key}`).toBeTruthy();
      }
    }
  });

  it('has a translation for every string in every non-English locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const keys = [...componentSource.matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)].map((m) => m[1].replace(/\\'/g, "'"));
    expect(keys.length).toBeGreaterThan(15);
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of keys) {
        if (!pack.phrases?.[key] && !pack.terms?.[key] && !pack.sections?.[key]) missing.push(`${meta.code}: ${key}`);
      }
    }
    expect(missing).toEqual([]);
  });
});
