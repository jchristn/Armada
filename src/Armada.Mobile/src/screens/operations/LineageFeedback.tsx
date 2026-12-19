import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { enumerateDisputes, enumerateEscalations, enumerateFindings, getEffectiveGuards, getFinding, getLineageRetrospective } from 'armada-ai-client';
import type { Dispute, Escalation, Finding, GuardLimitInForce, LineageRetrospective, LineageState } from 'armada-ai-client/types/models';
import { DISPUTE_DECISION_TEXT, disputeSides, findingOutcome, findingPlace, isUnsettled } from '@dashboard/lib/feedbackWords';
import { formatMissionDuration } from '@dashboard/lib/missionActions';
import { useNames } from '../../approvals/names';
import { Field, FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { FEEDBACK_LOOK } from '../../components/approvals/FeedbackFrame';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { Icon } from '../../components/ui/Icon';
import { ProgressBar } from '../../components/ui/ProgressBar';
import type { StatusTone } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { usePeople } from '../../resource/people';
import { useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

/** Rows shown of each kind; the rest is on the dashboard. */
const PAGE = 50;

/** The limits a lineage runs into, with what each counts. Catalog keys. */
const COUNTERS: Record<string, string> = {
  hopLimit: 'Hop {{used}} of {{limit}}',
  lineageWork: '{{used}} of {{limit}} answers and missions',
  lineageAge: 'Open for {{used}} of {{limit}} days',
  objectiveAge: 'Open for {{used}} of {{limit}} days',
};

/** Pure: the limits in force that this piece of work has used a part of, the fullest first. */
export function usedLimits(limits: readonly GuardLimitInForce[]): GuardLimitInForce[] {
  return limits.filter((one) => COUNTERS[one.setting] && one.enabled && one.used !== null && one.limit > 0).sort((a, b) => b.used! / b.limit - a.used! / a.limit);
}

/** How close an open piece of work is to each limit that would stop it, or what it took once it is closed. */
export function LineageCounters({ lineageId, state }: { lineageId: string; state: LineageState }) {
  const { t, locale } = useLocale();
  const formatNumber = (value: number) => value.toLocaleString(locale);
  const closed = state === 'Closed';
  const guards = useLoad(() => getEffectiveGuards({ lineageId }), [lineageId], { live: ['lineage.', 'mission.', 'freeze.'], enabled: !closed });
  const took = useLoad<LineageRetrospective>(() => getLineageRetrospective(lineageId), [lineageId, state], { enabled: closed });
  if (closed) {
    if (!took.data) return null;
    const { data } = took;
    return (
      <FieldCard title={t('What it took')} testID="lineage-took">
        <Field label={t('Time')} value={formatMissionDuration(data.elapsedMs, t)} />
        <Field label={t('Review rounds')} value={formatNumber(data.reworkRounds)} />
        <Field label={t('Decisions by people')} value={formatNumber(data.attentionActs)} />
        <Field label={t('Tokens')} value={formatNumber(data.tokens)} />
      </FieldCard>
    );
  }
  const limits = usedLimits(guards.data?.guards.flatMap((guard) => guard.limits) ?? []);
  if (limits.length === 0) return null;
  return (
    <FieldCard title={t('How close it is to its limits')} testID="lineage-counters">
      {limits.map((one) => {
        const percent = (one.used! / one.limit) * 100;
        const text = t(COUNTERS[one.setting], { used: formatNumber(one.used!), limit: formatNumber(one.limit) });
        return (
          <View key={one.setting} style={styles.counter} testID={`lineage-counter-${one.setting}`}>
            <AppText variant="label">{text}</AppText>
            <View style={styles.bar}><ProgressBar percent={percent} label={text} color={percent >= 100 ? 'danger' : percent >= 75 ? 'warning' : 'info'} /></View>
          </View>
        );
      })}
    </FieldCard>
  );
}

function findingTone(finding: Finding): StatusTone {
  if (!isUnsettled(finding)) return finding.disposition === 'Fixed' ? 'success' : 'skipped';
  return finding.state === 'Disputed' || finding.severity === 'Blocking' ? 'warning' : 'info';
}

function PartHead({ icon, text }: { icon: 'dispute' | 'escalation'; text: string }) {
  return (
    <View style={styles.head}>
      <Icon name={FEEDBACK_LOOK[icon].icon} color={FEEDBACK_LOOK[icon].color} size={20} />
      <AppText variant="label">{text}</AppText>
    </View>
  );
}

/** One finding in full: what is wrong, the fix asked for, what was done, and who decided when it was argued. */
function FindingSheet({ finding, dispute, decidedBy, onClose }: { finding: Finding; dispute: Dispute | null; decidedBy: string | null; onClose: () => void }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const history = useLoad(() => getFinding(finding.id), [finding.id], { live: ['finding.'] });
  const now = history.data?.finding ?? finding;
  const acts: Record<string, string> = {
    Filed: t('Found'), Disposed: t('Answered'), Verified: t('Checked and agreed'), Reopened: t('Checked and not agreed'), Decided: t('Decided'),
    AmendmentStarted: t('The plan is being changed'), AmendmentRefused: t('The plan was not changed'), Escalated: t('Passed up'),
  };
  return (
    <BottomSheet open title={t('Finding')} onClose={onClose} closeLabel={t('Close')} testID="finding-sheet">
      <AppText variant="subheading">{findingOutcome(t, now)}</AppText>
      <AppText variant="caption" muted>{t(now.severity === 'Blocking' ? 'Blocks the work' : 'Does not block the work')}</AppText>
      {findingPlace(now) ? <AppText variant="mono" selectable>{findingPlace(now)}</AppText> : null}
      <AppText selectable>{now.scenario}</AppText>
      <Field label={t('Found by')} value={now.authorEmployeeName ?? t('A person')} />
      {now.requiredFix ? <Field label={t('Fix it asks for')} value={now.requiredFix} /> : null}
      {now.evidence ? <Field label={t('Evidence')} value={now.evidence} /> : null}
      {now.dispositionReason ? <Field label={t('Reason')} value={now.dispositionReason} /> : null}
      {now.commitHash ? <Field label={t('Commit')} value={now.commitHash} mono /> : null}
      {now.verificationEvidence ? <Field label={t('What the check found')} value={now.verificationEvidence} /> : null}
      {dispute?.decision ? <Field label={t('{{name}} decided', { name: decidedBy ?? t('Somebody else') })} value={[t(DISPUTE_DECISION_TEXT[dispute.decision]), dispute.decisionReason].filter(Boolean).join('. ')} testID="finding-decision" /> : null}
      {history.data && history.data.events.length > 0 ? (
        <View testID="finding-history">
          <AppText variant="label" accessibilityRole="header">{t('History')}</AppText>
          {history.data.events.map((event) => <AppText key={event.id} variant="caption" muted>{`${formatDateTime(event.createdUtc)}: ${acts[event.act] ?? event.act}`}</AppText>)}
        </View>
      ) : history.error ? <AppText variant="caption" color="danger">{history.error}</AppText> : null}
      {now.subjectMissionId ? <Button label={t('Open Mission')} variant="secondary" onPress={() => { onClose(); router.push(`/missions/${encodeURIComponent(now.subjectMissionId!)}` as Href); }} /> : null}
    </BottomSheet>
  );
}

/**
 * What reviewers found in this work and what became of it, then what was argued and who decided, then what employees
 * asked. Each kind has its own heading with its icon. A part with nothing in it is left out, except the findings.
 */
export function LineageFeedback({ lineageId }: { lineageId: string }) {
  const { t, formatRelativeTime } = useLocale();
  const router = useRouter();
  const people = usePeople();
  const [open, setOpen] = useState<Finding | null>(null);
  const findings = useLoad(() => enumerateFindings({ lineageId, maxResults: PAGE }), [lineageId], { live: ['finding.', 'dispute.'], fallbackError: t('The findings could not be read.') });
  const disputes = useLoad(() => enumerateDisputes({ lineageId, maxResults: PAGE }), [lineageId], { live: ['dispute.'], fallbackError: t('The disputes could not be read.') });
  const escalations = useLoad(() => enumerateEscalations({ lineageId, maxResults: PAGE }), [lineageId], { live: ['escalation.'], fallbackError: t('The questions could not be read.') });
  const found = findings.data?.objects ?? [];
  const argued = (disputes.data?.objects ?? []).filter((one) => one.state !== 'Cancelled');
  const asked = escalations.data?.objects ?? [];
  const names = useNames([...argued.flatMap((one) => [...disputeSides(one), one.decidedByEmployeeId]), ...asked.flatMap((one) => [one.employeeId, one.answeredByEmployeeId])]);
  const who = (employeeId?: string | null, userId?: string | null) => (employeeId ? names[employeeId] ?? employeeId : userId ? people.get(userId) ?? t('A person') : null);
  const inbox = (id: string) => router.push(`/inbox?item=${encodeURIComponent(id)}` as Href);
  const error = findings.error || disputes.error || escalations.error;

  const unsettled = found.filter(isUnsettled).length;
  const total = findings.data?.totalRecords ?? found.length;
  const disputeOf = (finding: Finding) => argued.find((one) => one.id === finding.id) ?? null;

  function askedRow(one: Escalation) {
    const asker = who(one.employeeId) ?? t('Unknown');
    const answer = one.answerOption ? one.options[one.answerOption - 1]?.label ?? one.answerText : one.answerText;
    const subtitle = one.state === 'Answered' ? `${who(one.answeredByEmployeeId, one.answeredByUserId) ?? t('Somebody else')}: ${answer ?? '-'}` : t('{{name}} asks', { name: asker });
    return <ResourceRow key={one.id} title={one.question} subtitle={subtitle} badge={{ label: t(one.state === 'Open' ? 'Waits for an answer' : one.state), tone: one.state === 'Open' ? 'warning' : 'skipped' }} meta={formatRelativeTime(one.createdUtc)} onPress={one.state === 'Open' && one.level === 'Person' ? () => inbox(one.id) : undefined} testID={`lineage-escalation-${one.id}`} />;
  }

  return (
    <View testID="lineage-feedback">
      {error ? <AppText color="danger" accessibilityRole="alert" style={styles.note}>{error}</AppText> : null}
      <FieldCard title={t('What reviewers found')} testID="lineage-findings">
        <View style={styles.head}>
          <Icon name="search-circle" color="success" size={20} />
          <AppText variant="label">
            {!findings.data ? t('Loading...') : total === 0 ? t('Nothing. No reviewer reported a problem.') : unsettled === 0 && total <= PAGE ? t('{{count}} in all. Every one is settled.', { count: total }) : t('{{count}} in all, {{open}} not settled yet.', { count: total, open: unsettled })}
          </AppText>
        </View>
        {found.map((finding) => (
          <ResourceRow key={finding.id} title={finding.scenario} subtitle={[finding.authorEmployeeName, findingPlace(finding)].filter(Boolean).join(', ')} badge={{ label: findingOutcome(t, finding), tone: findingTone(finding) }} meta={formatRelativeTime(finding.createdUtc)} onPress={() => setOpen(finding)} testID={`lineage-finding-${finding.id}`} />
        ))}
        {total > found.length ? <AppText variant="caption" muted style={styles.note}>{t('and {{count}} more', { count: total - found.length })}</AppText> : null}
      </FieldCard>
      {argued.length > 0 ? (
        <FieldCard title={t('What was argued')} testID="lineage-disputes">
          <PartHead icon="dispute" text={t('{{done}} of {{count}} decided', { done: argued.filter((one) => one.decision).length, count: argued.length })} />
          {argued.map((one) => (
            <ResourceRow
              key={one.id}
              title={one.subject}
              subtitle={one.decision ? [t('{{name}} decided', { name: who(one.decidedByEmployeeId, one.decidedByUserId) ?? t('Somebody else') }), one.decisionReason].filter(Boolean).join(': ') : t('{{first}} and {{second}}', { first: who(one.author.employeeId) ?? t('The reviewer'), second: who(one.addressee.employeeId) ?? t('The other side') })}
              badge={{ label: t(one.decision ? DISPUTE_DECISION_TEXT[one.decision] : 'Waits for a decision'), tone: one.decision ? 'skipped' : 'warning' }}
              meta={formatRelativeTime(one.decidedUtc ?? one.createdUtc)}
              onPress={one.state === 'Open' && one.level === 'Person' ? () => inbox(one.id) : undefined}
              testID={`lineage-dispute-${one.id}`}
            />
          ))}
        </FieldCard>
      ) : null}
      {asked.length > 0 ? (
        <FieldCard title={t('What employees asked')} testID="lineage-escalations">
          <PartHead icon="escalation" text={t('{{done}} of {{count}} answered', { done: asked.filter((one) => one.state === 'Answered').length, count: asked.length })} />
          {asked.map(askedRow)}
        </FieldCard>
      ) : null}
      {open ? <FindingSheet finding={open} dispute={disputeOf(open)} decidedBy={who(disputeOf(open)?.decidedByEmployeeId, disputeOf(open)?.decidedByUserId)} onClose={() => setOpen(null)} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  counter: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, gap: spacing.xs },
  bar: { flexDirection: 'row' },
  head: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.lg, paddingVertical: spacing.sm },
  note: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm },
});
