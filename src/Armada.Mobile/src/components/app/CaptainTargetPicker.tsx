import { useRouter, type Href } from 'expo-router';
import { useEffect, useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { listCaptains, listHarbors, listRuntimeLogins } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import {
  CAPTAIN_TARGET_MODE_HINT, CAPTAIN_TARGET_MODE_TEXT, CAPTAIN_TARGET_MODES, STRICT_TOOLTIP, changeTargetMode, targetDraftError,
  type CaptainTargetDraft, type CaptainTargetMode,
} from '@dashboard/lib/captainTarget';
import { summarizePreview } from '@dashboard/lib/captainTargetPreview';
import { HARNESS_RUNTIMES, LOGIN_STATUS_TEXT, captainLoginText, loginHostLabel, loginIdentity, runtimeLabel } from '@dashboard/lib/runtimeLogins';
import { useCaptainTargetPreview } from '@dashboard/lib/useCaptainTargetPreview';
import type { Captain, Harbor, RuntimeLogin } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { targetBlockAdvice, type CaptainSelectionPreviewWithCounts } from '../../screens/captains/logins/loginsMobile';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { SelectField } from '../ui/SelectField';
import { SwitchField } from '../ui/SwitchField';
import { TextField } from '../ui/TextField';

/** Runtimes a runtime target may name: every harness plus API endpoints (the dashboard's list). */
export const TARGET_RUNTIMES: readonly string[] = [...HARNESS_RUNTIMES, 'ApiEndpoint'];

/** Band names of the preview, as English catalog keys. */
export const BAND_TEXT: Record<string, string> = {
  Comfortable: 'Plenty left',
  Constrained: 'Running low',
  Unknown: 'Usage unknown',
  Blocked: 'Blocked',
};

/**
 * The exact "matches now" line of a target preview (servers since the 1.6.0 fix-up send CandidateCount and
 * EligibleCount), or null when the server sent no counts.
 */
export function matchCountText(preview: CaptainSelectionPreviewWithCounts | null | undefined, t: (k: string, p?: Record<string, string | number>) => string): string | null {
  if (!preview || typeof preview.candidateCount !== 'number') return null;
  if (preview.candidateCount === 0) return t('No captain matches this choice. Add a captain or pick another target.');
  return t('Matches now: {{eligible}} of {{count}} captains can take it', { eligible: preview.eligibleCount ?? 0, count: preview.candidateCount });
}

export interface CaptainTargetPickerProps {
  value: CaptainTargetDraft;
  onChange: (draft: CaptainTargetDraft) => void;
  /** Employee the work runs as (for the preview); empty previews the Worker. */
  employee?: string;
  vesselId?: string;
  disabled?: boolean;
  /** Field label; defaults to "Who runs it". */
  label?: string;
  /** Captains the form already loaded; the picker loads them when omitted. */
  captains?: Captain[];
  /** Show the validation message (after a submit attempt). */
  showValidation?: boolean;
  testID?: string;
}

/**
 * Who runs a piece of work (1.6.0, the dashboard's CaptainTargetPicker): Automatic, This captain, Any captain on a
 * login, Any captain of a runtime (with an optional model), or Lowest usage of a runtime. Strict starts on for the
 * login and runtime modes, so "any Claude Code" waits for a match instead of running somewhere else. A live preview
 * (POST /api/v1/captain-selection/preview, debounced) says who would run it now, as which account, how much is left,
 * and the runner-up, or why it would wait and where to fix that. The preview keeps its space while it loads.
 */
export function CaptainTargetPicker({
  value, onChange, employee, vesselId, disabled = false, label, captains: givenCaptains, showValidation = false, testID = 'target',
}: CaptainTargetPickerProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const router = useRouter();
  const [loadedCaptains, setLoadedCaptains] = useState<Captain[] | null>(null);
  const [logins, setLogins] = useState<RuntimeLogin[] | null>(null);
  const [harbors, setHarbors] = useState<Harbor[]>([]);

  useEffect(() => {
    let cancelled = false;
    if (!givenCaptains) listAll(listCaptains).then((r) => { if (!cancelled) setLoadedCaptains(r?.objects ?? []); }).catch(() => { if (!cancelled) setLoadedCaptains([]); });
    listAll(listRuntimeLogins).then((r) => { if (!cancelled) setLogins(r?.objects ?? []); }).catch(() => { if (!cancelled) setLogins([]); });
    listHarbors().then((h) => { if (!cancelled) setHarbors(h ?? []); }).catch(() => undefined);
    return () => { cancelled = true; };
  }, [givenCaptains]);

  const captains = useMemo(() => givenCaptains ?? loadedCaptains ?? [], [givenCaptains, loadedCaptains]);
  const loginList = useMemo(() => logins ?? [], [logins]);
  const preview = useCaptainTargetPreview(value, { employee, vesselId, enabled: !disabled && value.mode !== 'auto' });
  const summary = preview.status === 'ready' && preview.preview ? summarizePreview(preview.preview, captains, loginList) : null;
  const error = targetDraftError(value);
  const runtimeMode = value.mode === 'runtime' || value.mode === 'lowestUsage';
  const set = (patch: Partial<CaptainTargetDraft>) => onChange({ ...value, ...patch });
  const pct = (n: number) => `${Math.round(n)}%`;

  let previewText: string;
  let fix: { label: string; path: string } | null = null;
  if (summary?.kind === 'selected') {
    previewText = [
      `${t('Will run on')} ${[summary.runtime, summary.captainName].filter(Boolean).join(', ')}`,
      summary.loginText ? t('as {{account}}', { account: summary.loginText }) : null,
      summary.availablePercent !== null ? t('({{percent}} of the limit left)', { percent: pct(summary.availablePercent) }) : null,
      summary.band ? t(BAND_TEXT[summary.band] ?? summary.band) : null,
    ].filter(Boolean).join(' ');
    if (summary.runnerUpName) previewText += `. ${t('Runner-up: {{name}}', { name: summary.runnerUpName })}`;
  } else if (summary?.kind === 'blocked') {
    const advice = targetBlockAdvice(summary.reasonCode);
    previewText = `${value.strict ? t('Would wait:') : t('No match now, would fall back:')} ${t(advice.text)}`;
    fix = advice.fixTo && advice.fixLabel ? { label: t(advice.fixLabel), path: advice.fixTo } : null;
  } else if (preview.status === 'idle') {
    previewText = t('Choose who runs it to see where it will run.');
  } else if (preview.status === 'unavailable') {
    previewText = t('Preview unavailable on this server. The choice still applies when you submit.');
  } else if (preview.status === 'error') {
    previewText = t('Preview unavailable right now. The choice still applies when you submit.');
  } else {
    previewText = t('Checking who would run it...');
  }
  const counts = matchCountText(preview.status === 'ready' ? preview.preview as CaptainSelectionPreviewWithCounts | null : null, t);

  return (
    <View testID={testID}>
      <SelectField
        label={label ?? t('Who runs it')}
        value={value.mode}
        options={CAPTAIN_TARGET_MODES.map((mode: CaptainTargetMode) => ({ value: mode, label: t(CAPTAIN_TARGET_MODE_TEXT[mode]), description: t(CAPTAIN_TARGET_MODE_HINT[mode]) }))}
        onChange={(mode) => onChange(changeTargetMode(value, mode as CaptainTargetMode))}
        placeholder={t(CAPTAIN_TARGET_MODE_TEXT.auto)}
        closeLabel={t('Close')}
        hint={t(CAPTAIN_TARGET_MODE_HINT[value.mode])}
        disabled={disabled}
        testID={`${testID}-mode`}
      />
      {value.mode === 'captain' ? (
        <SelectField
          label={t('Captain')}
          value={value.captainId}
          options={captains.filter((c) => c.active !== false || c.id === value.captainId).map((c) => ({ value: c.id, label: c.name, description: `${runtimeLabel(c.runtime)} · ${captainLoginText(c, t)}` }))}
          onChange={(captainId) => set({ captainId })}
          placeholder={loadedCaptains === null && !givenCaptains ? t('Loading...') : t('Choose a captain...')}
          closeLabel={t('Close')}
          searchLabel={t('Search captains')}
          error={showValidation && error ? t(error) : null}
          disabled={disabled}
          testID={`${testID}-captain`}
        />
      ) : null}
      {value.mode === 'login' ? (
        <SelectField
          label={t('Login')}
          value={value.loginId}
          options={loginList.map((l) => ({ value: l.id, label: loginIdentity(l), description: `${runtimeLabel(l.runtime)} · ${loginHostLabel(l.harborId, harbors, t, l.hostName)} · ${t(LOGIN_STATUS_TEXT[l.status] ?? l.status)}` }))}
          onChange={(loginId) => set({ loginId })}
          placeholder={logins === null ? t('Loading...') : t('Choose a login...')}
          closeLabel={t('Close')}
          searchLabel={t('Search logins')}
          hint={logins !== null && loginList.length === 0 ? t('No logins yet.') : null}
          error={showValidation && error ? t(error) : null}
          disabled={disabled}
          testID={`${testID}-login`}
        />
      ) : null}
      {runtimeMode ? (
        <>
          <SelectField
            label={t('Runtime')}
            value={value.runtime}
            options={TARGET_RUNTIMES.map((r) => ({ value: r, label: runtimeLabel(r) }))}
            onChange={(runtime) => set({ runtime })}
            placeholder={t('Choose a runtime...')}
            closeLabel={t('Close')}
            error={showValidation && error ? t(error) : null}
            disabled={disabled}
            testID={`${testID}-runtime`}
          />
          <TextField
            label={t('Model (optional)')}
            value={value.model}
            onChangeText={(model) => set({ model })}
            placeholder={t('Any model')}
            hint={t('Only captains on exactly this model (not case sensitive). Leave blank for any model of the runtime.')}
            autoCapitalize="none"
            autoCorrect={false}
            editable={!disabled}
            testID={`${testID}-model`}
          />
        </>
      ) : null}
      {value.mode !== 'auto' ? (
        <>
          <SwitchField
            label={t('Strict')}
            value={value.strict}
            onChange={(strict) => set({ strict })}
            hint={`${value.strict ? t('Waits for a match') : t('May fall back to other captains')}. ${t(STRICT_TOOLTIP)}`}
            disabled={disabled}
            testID={`${testID}-strict`}
          />
          <View
            style={[styles.preview, { borderColor: summary?.kind === 'blocked' ? colors.warning : colors.border, backgroundColor: colors.surfaceRaised }]}
            accessibilityLiveRegion="polite"
            testID={`${testID}-preview`}
          >
            <AppText variant="caption" muted={!summary} color={summary?.kind === 'blocked' ? 'warning' : undefined} testID={`${testID}-preview-text`}>{previewText}</AppText>
            {counts ? <AppText variant="caption" muted testID={`${testID}-preview-counts`}>{counts}</AppText> : null}
            {fix ? <Button label={fix.label} variant="ghost" icon="open-outline" onPress={() => router.push(fix!.path as Href)} testID={`${testID}-preview-fix`} style={styles.fix} /> : null}
          </View>
        </>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  // Reserved height so the form does not jump as the preview loads and changes.
  preview: { minHeight: 64, borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, marginBottom: spacing.lg, gap: spacing.xs },
  fix: { marginBottom: 0, alignSelf: 'flex-start' },
});
