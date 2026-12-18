import { describeCaptainTarget, STRATEGY_TEXT } from '@dashboard/lib/captainTarget';
import { LOGIN_STATUS_TEXT, loginIdentity } from '@dashboard/lib/runtimeLogins';
import { routingBucketLabel, selectionBandText, targetSourceText } from '@dashboard/lib/usageSelection';
import type { CaptainSelectionCandidateView, CaptainSelectionStrategy, CaptainTarget, CaptainTargetSource, RuntimeLogin } from 'armada-ai-client/types/models';
import { KeyValueRow } from '../../../components/ui';
import type { Translate } from '../../../i18n/LocaleContext';
import { useLocale } from '../../../i18n/LocaleContext';

/** The 1.6.0 explanation fields a decision or preview carries. */
export interface SelectionExplanationFields {
  target?: CaptainTarget | null;
  targetSource?: CaptainTargetSource | null;
  effectiveStrategy?: CaptainSelectionStrategy | null;
  strategySource?: CaptainTargetSource | null;
  selectedLoginId?: string | null;
  selectedBand?: CaptainSelectionCandidateView['band'] | null;
  selectedAvailablePercent?: number | null;
  selectedRoutingBucket?: string | null;
  selectedCaptainId?: string | null;
  selectedCaptainName?: string | null;
}

/** True when the decision recorded any 1.6.0 explanation (older decisions have none). */
export function hasExplanation(fields: SelectionExplanationFields | null | undefined): boolean {
  if (!fields) return false;
  return !!(fields.target || fields.targetSource || fields.effectiveStrategy || fields.strategySource || fields.selectedLoginId || fields.selectedRoutingBucket);
}

/** The explanation lines (label, value), pure so tests read them without rendering. */
export interface ExplanationLine {
  key: 'asked' | 'strategy' | 'runsAs' | 'matched';
  label: string;
  value: string;
  loginId?: string | null;
}

export function explanationLines(fields: SelectionExplanationFields, logins: Map<string, RuntimeLogin | null>, t: Translate, locale?: string): ExplanationLine[] {
  const login = fields.selectedLoginId ? logins.get(fields.selectedLoginId) : undefined;
  const percent = fields.selectedAvailablePercent;
  const left = percent == null || !Number.isFinite(percent) ? null
    : new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 0 }).format(Math.max(0, Math.min(100, percent)) / 100);
  const source = (s: CaptainTargetSource | null | undefined) => (s ? ` ${t(targetSourceText[s])}` : '');
  const asked = fields.target
    ? describeCaptainTarget(fields.target, t, {
      captainName: (id) => (id === fields.selectedCaptainId ? fields.selectedCaptainName : null),
      loginName: (id) => { const l = logins.get(id); return l ? loginIdentity(l) : null; },
    })
    : t('Automatic routing');
  const runsAs = [
    fields.selectedLoginId ? (login ? `${loginIdentity(login)} (${t(LOGIN_STATUS_TEXT[login.status] ?? login.status)})` : fields.selectedLoginId) : t('Host default login'),
    fields.selectedBand ? t(selectionBandText[fields.selectedBand]) : null,
    left ? t('{{percent}} left', { percent: left }) : null,
  ].filter(Boolean).join(', ');
  const lines: ExplanationLine[] = [
    { key: 'asked', label: t('Asked for'), value: `${asked}${source(fields.targetSource)}` },
    { key: 'strategy', label: t('Strategy'), value: `${fields.effectiveStrategy ? t(STRATEGY_TEXT[fields.effectiveStrategy]) : t('Unknown')}${source(fields.strategySource)}` },
    { key: 'runsAs', label: t('Runs as'), value: runsAs, loginId: fields.selectedLoginId ?? null },
  ];
  if (fields.selectedRoutingBucket) lines.push({ key: 'matched', label: t('Matched by'), value: t(routingBucketLabel(fields.selectedRoutingBucket)) });
  return lines;
}

/**
 * Why this captain and login (the dashboard's SelectionExplanation): what the work asked for and where that came
 * from, which strategy ranked the candidates and where it came from, the login that won with its band and remaining
 * allowance (tap to open it), and the routing step that matched.
 */
export function SelectionExplanationView({ fields, logins, onOpen, testID = 'selection-explanation' }: {
  fields: SelectionExplanationFields;
  logins: Map<string, RuntimeLogin | null>;
  onOpen: (path: string) => void;
  testID?: string;
}) {
  const { t, locale } = useLocale();
  return (
    <>
      {explanationLines(fields, logins, t, locale).map((line) => (
        <KeyValueRow
          key={line.key}
          label={line.label}
          value={line.value}
          onPress={line.loginId ? () => onOpen(`/captains/logins/${encodeURIComponent(line.loginId!)}`) : undefined}
          testID={`${testID}-${line.key}`}
        />
      ))}
    </>
  );
}
