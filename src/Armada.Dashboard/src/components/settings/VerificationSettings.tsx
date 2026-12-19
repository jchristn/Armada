import { useEffect, useState } from 'react';
import { updateSettings } from 'armada-ai-client';
import type { VerificationSettingsData } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';

/** The tiers of reviewed work, in the order the server has them. */
export const VERIFICATION_TIERS = ['economy', 'standard', 'premium'] as const;
export type VerificationTier = (typeof VERIFICATION_TIERS)[number];

/** What the person typed for each tier, in percent; empty is not set. */
export type VerificationDraft = Record<VerificationTier, string>;

const TIER_TEXT: Record<VerificationTier, string> = { economy: 'Economy', standard: 'Standard', premium: 'Premium' };

export function toVerificationDraft(settings: VerificationSettingsData | null | undefined): VerificationDraft {
  const percent = (tier: VerificationTier) => {
    const rate = settings?.minDetectionRate?.[tier];
    return rate === null || rate === undefined ? '' : String(Math.round(rate * 1000) / 10);
  };
  return { economy: percent('economy'), standard: percent('standard'), premium: percent('premium') };
}

/** Whether a typed value is empty or a share of 100. */
export function isVerificationValue(text: string): boolean {
  const value = Number(text);
  return text.trim() === '' || (Number.isFinite(value) && value >= 0 && value <= 100);
}

/** The PUT body of a valid draft. All tiers are sent, because the server replaces the whole object. */
export function verificationPayload(draft: VerificationDraft): VerificationSettingsData {
  const rate = (text: string) => (text.trim() === '' ? null : Number(text) / 100);
  return { minDetectionRate: { economy: rate(draft.economy), standard: rate(draft.standard), premium: rate(draft.premium) } };
}

interface VerificationSettingsProps {
  settings: VerificationSettingsData | null | undefined;
  locked: boolean;
  onSaved: (updated: Record<string, unknown>) => void;
  notify: (severity: 'success' | 'error', message: string) => void;
}

/** What a reviewer must have shown before it may review work of a tier. Every tier stays empty until a person sets it. */
export default function VerificationSettings({ settings, locked, onSaved, notify }: VerificationSettingsProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<VerificationDraft>(() => toVerificationDraft(settings));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);
  useEffect(() => { if (!dirty) setDraft(toVerificationDraft(settings)); }, [settings, dirty]);
  const valid = VERIFICATION_TIERS.every((tier) => isVerificationValue(draft[tier]));

  async function save() {
    setSaving(true);
    try {
      const updated = await updateSettings({ verification: verificationPayload(draft) });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('The minimums for reviewers are saved and apply from the next review.'));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="settings-section" style={{ marginTop: '1.5rem' }} data-testid="verification-settings">
      <h3>{t('Minimum for Reviewers')}</h3>
      <p className="text-muted section-intro">{t('The share of planted defects a reviewer must have found before it may review work of a tier. Armada sets none: while a box is empty, nobody is refused for it.')}</p>
      <p className="text-muted section-intro">{t('A reviewer that was measured below the minimum does not get the review. The work waits for another one, or goes on with a note, as the Judge strength rule of the pipeline says; with the rule off, this does nothing. A reviewer that was never measured is not refused. A few reviews can be far off the truth, so measure with several runs first.')}</p>
      <fieldset disabled={locked} className="settings-fieldset">
        <div className="settings-grid">
          {VERIFICATION_TIERS.map((tier) => {
            const id = `verification-${tier}`;
            const ok = isVerificationValue(draft[tier]);
            return (
              <div className="form-group" key={tier}>
                <label htmlFor={id}>{t('{{tier}} work (%)', { tier: t(TIER_TEXT[tier]) })}</label>
                <input id={id} type="number" min={0} max={100} step="any" placeholder={t('Not set')} value={draft[tier]} aria-invalid={!ok} aria-describedby={`${id}-help`}
                  onChange={(event) => { const { value } = event.target; setDraft((current) => ({ ...current, [tier]: value })); setDirty(true); }} />
                <span id={`${id}-help`} className={ok ? 'text-dim form-help' : 'field-error'}>{!ok ? t('Must be from 0 to 100, or empty.') : draft[tier].trim() === '' ? t('Not set: nobody is refused.') : t('Below {{percent}}% of the planted defects, a measured reviewer is refused.', { percent: draft[tier] })}</span>
              </div>
            );
          })}
        </div>
        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!valid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>{saving ? t('Saving...') : t('Save Minimums')}</button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => setDirty(false)} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
