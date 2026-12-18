import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import catalogSource from '../../../../Armada.Core/Resources/i18n/armada.json?raw';
import componentSource from './RuntimeLoginSettings.tsx?raw';
import RuntimeLoginSettings from './RuntimeLoginSettings';
import { updateSettings } from 'armada-ai-client';
import { translateTemplate } from '../../i18n/runtime';
import type { I18nCatalog } from '../../i18n/runtime';
import type { RuntimeLoginSettings as Data } from 'armada-ai-client/types/models';
import { buildRuntimeLoginSettings, isNumericVersion, runtimeKey, runtimeLoginDraft, validateRuntimeLoginDraft } from '../../lib/runtimeLoginSettings';

vi.mock('armada-ai-client', () => ({ updateSettings: vi.fn() }));
const localeValue = {
  t: (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params),
  locale: 'en',
};
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => localeValue }));

// As the client returns it: dictionary keys camelized.
const stored: Data = {
  managedRoot: '~/.armada/logins', verifyIntervalMinutes: 60, probeTimeoutSeconds: 20, expiryWarningDays: 7, identityDisplay: 'Full',
  renewalLeadMinutes: 30, usageRefreshMinutes: 15, antigravityMinimumVersion: '1.5.7', antigravityKnownGoodVersions: ['1.5.7', '1.5.18'],
  antigravityProbeTimeoutSeconds: 5,
  launch: { inheritedCredentialVariables: ['ANTHROPIC_API_KEY'], apiKeyFileName: 'armada-api-key', maxApiKeyFileBytes: 65536, geminiForceFileStorage: true,
    apiKeyVariables: { claudeCode: 'ANTHROPIC_API_KEY', codex: 'OPENAI_API_KEY' } },
};

function mount(locked = false) {
  const onSaved = vi.fn();
  const notify = vi.fn();
  render(<RuntimeLoginSettings runtimeLogins={stored} locked={locked} onSaved={onSaved} notify={notify} />);
  return { onSaved, notify };
}

describe('runtime login settings logic', () => {
  it('validates every bound and the version and file name rules', () => {
    const draft = runtimeLoginDraft(stored);
    expect(validateRuntimeLoginDraft(draft)).toEqual({});
    expect(validateRuntimeLoginDraft({ ...draft, numbers: { ...draft.numbers, verifyIntervalMinutes: '4' } })).toHaveProperty('numbers.verifyIntervalMinutes');
    expect(validateRuntimeLoginDraft({ ...draft, numbers: { ...draft.numbers, probeTimeoutSeconds: '121' } })).toHaveProperty('numbers.probeTimeoutSeconds');
    expect(validateRuntimeLoginDraft({ ...draft, numbers: { ...draft.numbers, expiryWarningDays: '1.5' } })).toHaveProperty('numbers.expiryWarningDays');
    expect(validateRuntimeLoginDraft({ ...draft, numbers: { ...draft.numbers, maxApiKeyFileBytes: '63' } })).toHaveProperty('numbers.maxApiKeyFileBytes');
    expect(validateRuntimeLoginDraft({ ...draft, antigravityMinimumVersion: '1' })).toHaveProperty('antigravityMinimumVersion');
    expect(validateRuntimeLoginDraft({ ...draft, antigravityKnownGoodVersions: ['1.5', 'beta'] })).toHaveProperty('antigravityKnownGoodVersions');
    expect(validateRuntimeLoginDraft({ ...draft, apiKeyFileName: 'keys/armada' })).toHaveProperty('apiKeyFileName');
    expect(validateRuntimeLoginDraft({ ...draft, managedRoot: ' ' })).toHaveProperty('managedRoot');
    expect(validateRuntimeLoginDraft({ ...draft, apiKeyVariables: { ClaudeCode: 'BAD NAME' } })).toHaveProperty('apiKeyVariables.ClaudeCode');
    expect(isNumericVersion('1.5.18')).toBe(true);
    expect(isNumericVersion('1.5.18.2.1')).toBe(false);
    expect(runtimeKey('claudeCode')).toBe('ClaudeCode');
  });

  it('builds the whole group with runtime names restored', () => {
    const body = buildRuntimeLoginSettings(runtimeLoginDraft(stored));
    expect(body.launch?.apiKeyVariables).toEqual({ ClaudeCode: 'ANTHROPIC_API_KEY', Codex: 'OPENAI_API_KEY' });
    expect(body.verifyIntervalMinutes).toBe(60);
    expect(body.antigravityKnownGoodVersions).toEqual(['1.5.7', '1.5.18']);
  });

  it('uses defaults for a server that sends nothing', () => {
    const draft = runtimeLoginDraft(null);
    expect(draft.numbers.usageRefreshMinutes).toBe('15');
    expect(draft.managedRoot).toBe('~/.armada/logins');
  });
});

describe('RuntimeLoginSettings', () => {
  beforeEach(() => vi.mocked(updateSettings).mockReset());

  it('renders every setting with its label', () => {
    mount();
    for (const label of ['Verify every (minutes)', 'Check timeout (seconds)', 'Warn before expiry (days)', 'Refresh usage every (minutes)', 'Renew before expiry (minutes)',
      'Account email display', 'Managed login directory', 'API key file name', 'Largest API key file (bytes)', 'Claude Code key variable', 'Codex key variable',
      'Minimum agy version', 'agy version check timeout (seconds)']) {
      expect(screen.getByLabelText(label)).toBeInTheDocument();
    }
    expect(screen.getByRole('checkbox', { name: 'Keep Gemini sign-ins in the login directory' })).toBeChecked();
    expect(screen.getByText('Credential variables removed at launch')).toBeInTheDocument();
    expect(screen.getByText('Verified agy versions')).toBeInTheDocument();
    expect(screen.getByLabelText('Verify every (minutes)')).toHaveAttribute('min', '5');
    expect(screen.getByLabelText('Verify every (minutes)')).toHaveAttribute('max', '1440');
  });

  it('blocks saving an out-of-range value and shows the range at the field', () => {
    mount();
    fireEvent.change(screen.getByLabelText('Check timeout (seconds)'), { target: { value: '500' } });
    expect(screen.getByText('Must be a whole number from 5 to 120.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Save Runtime Login Settings' })).toBeDisabled();
  });

  it('saves only the changed members and reports success', async () => {
    vi.mocked(updateSettings).mockResolvedValue({ runtimeLogins: stored } as never);
    const { onSaved, notify } = mount();
    fireEvent.change(screen.getByLabelText('Account email display'), { target: { value: 'Masked' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save Runtime Login Settings' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledTimes(1));
    const sent = vi.mocked(updateSettings).mock.calls[0][0] as { runtimeLogins: Data };
    expect(sent.runtimeLogins).toEqual({ identityDisplay: 'Masked' });
    await waitFor(() => expect(notify).toHaveBeenCalledWith('success', 'Runtime login settings saved and applied.'));
    expect(onSaved).toHaveBeenCalled();
  });

  it('saves the 1.6.0 switches and only the launch members that changed', async () => {
    vi.mocked(updateSettings).mockResolvedValue({ runtimeLogins: stored } as never);
    mount();
    fireEvent.click(screen.getByLabelText('Renew sign-ins automatically'));
    fireEvent.click(screen.getByLabelText('Open sign-in terminals on the Admiral desktop'));
    fireEvent.click(screen.getByLabelText('Keep Gemini sign-ins in the login directory'));
    fireEvent.click(screen.getByRole('button', { name: 'Save Runtime Login Settings' }));
    await waitFor(() => expect(updateSettings).toHaveBeenCalledTimes(1));
    const sent = vi.mocked(updateSettings).mock.calls[0][0] as unknown as { runtimeLogins: Record<string, unknown> };
    expect(Object.keys(sent.runtimeLogins).sort()).toEqual(['admiralOpensSignInTerminal', 'launch', 'renewalEnabled']);
    expect(sent.runtimeLogins.launch).toEqual({ geminiForceFileStorage: expect.any(Boolean) });
  });

  it('is read-only when locked', () => {
    mount(true);
    expect(screen.getByLabelText('Verify every (minutes)')).toBeDisabled();
  });

  it('has every string translated in every locale', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const keys = new Set<string>();
    for (const m of componentSource.matchAll(/\bt\(\s*'((?:[^'\\]|\\.)*)'/g)) keys.add(m[1].replace(/\\'/g, "'"));
    for (const key of ['Must be a whole number from {{min}} to {{max}}.', 'Enter a numeric version such as 1.5.7.', 'Every version must be numeric, such as 1.5.18.',
      'List at most 64 versions.', 'Enter a plain file name with no folder separators.', 'Enter an environment variable name such as ANTHROPIC_API_KEY.',
      'Enter a directory, for example ~/.armada/logins.']) keys.add(key);
    const missing: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      for (const key of keys) if (!catalog.locales[meta.code]?.phrases?.[key] && !catalog.locales[meta.code]?.terms?.[key]) missing.push(`${meta.code}: ${key}`);
    }
    expect(missing).toEqual([]);
  });
});
