import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { listCaptains, listHarbors, listRuntimeLogins } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { useLocale } from '../../context/LocaleContext';
import type { Captain, Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import {
  CAPTAIN_TARGET_MODE_HINT, CAPTAIN_TARGET_MODE_TEXT, CAPTAIN_TARGET_MODES, STRICT_TOOLTIP, changeTargetMode, targetDraftError,
  type CaptainTargetDraft, type CaptainTargetMode,
} from '../../lib/captainTarget';
import { HARNESS_RUNTIMES, LOGIN_STATUS_TEXT, captainLoginText, loginHostLabel, loginIdentity, runtimeLabel } from '../../lib/runtimeLogins';
import { previewBlockAdvice, summarizePreview } from '../../lib/captainTargetPreview';
import { useCaptainTargetPreview } from '../../lib/useCaptainTargetPreview';
import './CaptainTargetPicker.css';

/** Runtimes a runtime target may name: every harness plus API endpoints. */
const TARGET_RUNTIMES: readonly string[] = [...HARNESS_RUNTIMES, 'ApiEndpoint'];

const BAND_TEXT: Record<string, string> = {
  Comfortable: 'Plenty left',
  Constrained: 'Running low',
  Unknown: 'Usage unknown',
  Blocked: 'Blocked',
};

export interface CaptainTargetPickerProps {
  value: CaptainTargetDraft;
  onChange: (draft: CaptainTargetDraft) => void;
  /** Employee the work runs as (for the preview); '*' or empty previews the Worker. */
  employee?: string;
  /** Vessel of the work (for the preview). */
  vesselId?: string;
  disabled?: boolean;
  /** Unique prefix for element ids and the radio group name. */
  idPrefix: string;
  /** Tighter layout for table rows and dialogs. */
  compact?: boolean;
  /** Already-translated legend; omitted renders none (the caller labels the section). */
  label?: string;
  /** Captains and logins the caller already loaded; the picker loads them when omitted. */
  captains?: Captain[];
  logins?: RuntimeLogin[];
  /** Show the field validation message (after a submit attempt). */
  showValidation?: boolean;
  /** Called with true when the preview finds no captain for a complete target (stage editors warn on it). */
  onMatchesNothing?: (nothing: boolean) => void;
}

/**
 * Who runs a piece of work (1.6.0): Automatic, this captain, any captain on a login, any captain of a runtime, or
 * the lowest-usage captain of a runtime; a Strict toggle (on by default for the login and runtime modes) that says
 * whether the work waits for a match or may fall back; and a live "will run on" preview in a reserved area so the
 * form does not shift as it loads.
 */
export default function CaptainTargetPicker({
  value, onChange, employee, vesselId, disabled = false, idPrefix, compact = false, label, captains: givenCaptains, logins: givenLogins,
  showValidation = false, onMatchesNothing,
}: CaptainTargetPickerProps) {
  const { t } = useLocale();
  const [loadedCaptains, setLoadedCaptains] = useState<Captain[] | null>(null);
  const [loadedLogins, setLoadedLogins] = useState<RuntimeLogin[] | null>(null);
  const [harbors, setHarbors] = useState<Harbor[]>([]);

  useEffect(() => {
    let cancelled = false;
    if (!givenCaptains) listAll(listCaptains).then((r) => { if (!cancelled) setLoadedCaptains(r.objects); }).catch(() => { if (!cancelled) setLoadedCaptains([]); });
    if (!givenLogins) listAll(listRuntimeLogins).then((r) => { if (!cancelled) setLoadedLogins(r.objects); }).catch(() => { if (!cancelled) setLoadedLogins([]); });
    listHarbors().then((h) => { if (!cancelled) setHarbors(h); }).catch(() => undefined);
    return () => { cancelled = true; };
  }, [givenCaptains, givenLogins]);

  const captains = useMemo(() => givenCaptains ?? loadedCaptains ?? [], [givenCaptains, loadedCaptains]);
  const logins = useMemo(() => givenLogins ?? loadedLogins ?? [], [givenLogins, loadedLogins]);
  const preview = useCaptainTargetPreview(value, { employee, vesselId, enabled: !disabled && value.mode !== 'auto' });
  const summary = preview.status === 'ready' && preview.preview ? summarizePreview(preview.preview, captains, logins) : null;
  // The exact count when the server sends it (no captain matches at all); otherwise any blocked preview.
  const matchesNothing = summary ? (summary.candidateCount !== null ? summary.candidateCount === 0 : summary.kind === 'blocked') : false;

  useEffect(() => { onMatchesNothing?.(matchesNothing); }, [matchesNothing, onMatchesNothing]);

  const error = targetDraftError(value);
  const runtimeMode = value.mode === 'runtime' || value.mode === 'lowestUsage';
  const set = (patch: Partial<CaptainTargetDraft>) => onChange({ ...value, ...patch });
  const pct = (n: number) => `${new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 }).format(n)}%`;

  return (
    <div className={`target-picker${compact ? ' target-picker-compact' : ''}`} id={`${idPrefix}-target`}>
      {label && <div className="target-picker-legend" id={`${idPrefix}-target-legend`}>{label}</div>}
      <div className="segmented target-picker-modes" role="radiogroup" aria-label={label ?? t('Who runs it')}>
        {CAPTAIN_TARGET_MODES.map((mode: CaptainTargetMode) => (
          <label key={mode} className={`segmented-option${value.mode === mode ? ' active' : ''}`} title={t(CAPTAIN_TARGET_MODE_HINT[mode])}>
            <input
              type="radio"
              name={`${idPrefix}-target-mode`}
              value={mode}
              checked={value.mode === mode}
              disabled={disabled}
              onChange={() => onChange(changeTargetMode(value, mode))}
            />
            <span>{t(CAPTAIN_TARGET_MODE_TEXT[mode])}</span>
          </label>
        ))}
      </div>
      <p className="target-picker-hint text-dim">{t(CAPTAIN_TARGET_MODE_HINT[value.mode])}</p>

      {value.mode !== 'auto' && (
        <div className="target-picker-fields">
          {value.mode === 'captain' && (
            <label className="target-picker-field">
              <span>{t('Captain')}</span>
              <select aria-label={t('Captain')} value={value.captainId} disabled={disabled} onChange={(e) => set({ captainId: e.target.value })} aria-invalid={showValidation && !!error}>
                <option value="">{loadedCaptains === null && !givenCaptains ? t('Loading...') : t('Choose a captain...')}</option>
                {captains.map((c) => (
                  <option key={c.id} value={c.id} disabled={c.active === false}>
                    {`${c.name} (${runtimeLabel(c.runtime)}) - ${captainLoginText(c, t)}`}
                  </option>
                ))}
              </select>
            </label>
          )}
          {value.mode === 'login' && (
            <label className="target-picker-field">
              <span>{t('Login')}</span>
              <select aria-label={t('Login')} value={value.loginId} disabled={disabled} onChange={(e) => set({ loginId: e.target.value })} aria-invalid={showValidation && !!error}>
                <option value="">{loadedLogins === null && !givenLogins ? t('Loading...') : t('Choose a login...')}</option>
                {logins.map((l) => (
                  <option key={l.id} value={l.id}>
                    {`${loginIdentity(l)} (${runtimeLabel(l.runtime)}, ${loginHostLabel(l.harborId, harbors, t, l.hostName)}) - ${t(LOGIN_STATUS_TEXT[l.status] ?? l.status)}`}
                  </option>
                ))}
              </select>
              {logins.length === 0 && loadedLogins !== null && (
                <small className="text-dim">{t('No logins yet.')} <Link to="/captains?tab=logins">{t('Add a login')}</Link></small>
              )}
            </label>
          )}
          {runtimeMode && (
            <>
              <label className="target-picker-field">
                <span>{t('Captain runtime')}</span>
                <select aria-label={t('Captain runtime')} value={value.runtime} disabled={disabled} onChange={(e) => set({ runtime: e.target.value })} aria-invalid={showValidation && !!error}>
                  <option value="">{t('Choose a runtime...')}</option>
                  {TARGET_RUNTIMES.map((r) => <option key={r} value={r}>{runtimeLabel(r)}</option>)}
                </select>
              </label>
              <label className="target-picker-field">
                <span>{t('Model (optional)')}</span>
                <input
                  aria-label={t('Model (optional)')}
                  value={value.model}
                  disabled={disabled}
                  placeholder={t('Any model')}
                  title={t('Only captains on exactly this model (not case sensitive). Leave blank for any model of the runtime.')}
                  onChange={(e) => set({ model: e.target.value })}
                />
              </label>
            </>
          )}
        </div>
      )}

      {showValidation && error && <div className="field-error" role="alert">{t(error)}</div>}

      {value.mode !== 'auto' && (
        <div className="target-picker-strict">
          <label className="target-picker-strict-toggle">
            <input type="checkbox" checked={value.strict} disabled={disabled} onChange={(e) => set({ strict: e.target.checked })} aria-describedby={`${idPrefix}-strict-help`} />
            <span>{t('Strict')}</span>
          </label>
          <span className="target-picker-info" tabIndex={0} role="img" aria-label={t(STRICT_TOOLTIP)} title={t(STRICT_TOOLTIP)}>?</span>
          <span id={`${idPrefix}-strict-help`} className="text-dim target-picker-strict-line">
            {value.strict ? t('Waits for a match') : t('May fall back to other captains')}
          </span>
        </div>
      )}

      {value.mode !== 'auto' && (
        <div className="target-picker-preview" aria-live="polite" data-status={preview.status}>
          {preview.status === 'idle' && <span className="text-dim">{t('Choose who runs it to see where it will run.')}</span>}
          {preview.status === 'loading' && !summary && <span className="text-dim">{t('Checking who would run it...')}</span>}
          {preview.status === 'unavailable' && <span className="text-dim">{t('Preview unavailable on this server. The choice still applies when you submit.')}</span>}
          {preview.status === 'error' && <span className="text-dim">{t('Preview unavailable right now. The choice still applies when you submit.')}</span>}
          {summary?.kind === 'selected' && (
            <span className="target-picker-preview-selected">
              <strong>{t('Will run on')}</strong>{' '}
              <span>{[summary.runtime, summary.captainName].filter(Boolean).join(', ')}</span>
              {summary.loginText && <> {t('as {{account}}', { account: summary.loginText })}</>}
              {summary.availablePercent !== null && <span className="target-picker-preview-left"> {t('({{percent}} of the limit left)', { percent: pct(summary.availablePercent) })}</span>}
              {summary.band && <span className={`target-picker-band target-picker-band-${summary.band.toLowerCase()}`}>{t(BAND_TEXT[summary.band] ?? summary.band)}</span>}
              {summary.runnerUpName && <span className="text-dim target-picker-runner-up"> {t('Runner-up: {{name}}', { name: summary.runnerUpName })}</span>}
            </span>
          )}
          {summary && summary.candidateCount !== null && (
            <span className="text-dim target-picker-matches" data-testid={`${idPrefix}-matches`}>
              {summary.candidateCount === 0
                ? t('No captain matches this choice.')
                : t('Matches now: {{eligible}} of {{count}} captains can take it', { eligible: summary.eligibleCount ?? 0, count: summary.candidateCount })}
            </span>
          )}
          {summary?.kind === 'blocked' && (() => {
            const advice = previewBlockAdvice(summary.reasonCode);
            return (
              <span className="target-picker-preview-blocked">
                <strong>{value.strict ? t('Would wait:') : t('No match now, would fall back:')}</strong> {t(advice.text)}
                {advice.fixTo && advice.fixLabel && <> <Link to={advice.fixTo}>{t(advice.fixLabel)}</Link></>}
              </span>
            );
          })()}
        </div>
      )}
    </div>
  );
}
