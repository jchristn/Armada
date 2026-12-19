import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { enumerateDisputes, enumerateEscalations, enumerateFindings, getEffectiveGuards, getFinding, getLineageSummary } from 'armada-ai-client';
import type { Dispute, Escalation, Finding, LineageState } from 'armada-ai-client/types/models';
import { DISPUTE_STATE_TEXT, disputeDecisionText, ESCALATION_STATE_TEXT, escalationAnswerText, FEEDBACK_EVENT_PREFIXES, FINDING_ACT_TEXT, FINDING_SEVERITY_TEXT, findingPlace, findingTitle, isUnsettledFinding } from '@dashboard/lib/feedback';
import { disputeSides, findingOutcome } from '@dashboard/lib/feedbackWords';
import { guardShare, lineageCounters } from '@dashboard/lib/guards';
import { lineageFacts } from '@dashboard/lib/lineageSummaryWords';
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

/** What this work took: up to now while it is open, and in all, with how it ended, once it is closed. */
export function LineageTook({ lineageId, state }: { lineageId: string; state: LineageState }) {
  const { t, locale } = useLocale();
  const { data } = useLoad(() => getLineageSummary(lineageId), [lineageId, state], { live: state === 'Closed' ? [] : ['lineage.', 'mission.'] });
  if (!data) return null;
  return (
    <FieldCard title={t(state === 'Closed' ? 'What it took' : 'What it took so far')} testID="lineage-took">
      {lineageFacts(t, data, state, (value) => value.toLocaleString(locale)).map((fact) => <Field key={fact.key} label={t(fact.label)} value={fact.value} testID={`lineage-took-${fact.key}`} />)}
    </FieldCard>
  );
}

/** How close an open piece of work is to each limit that would stop it. */
export function LineageCounters({ lineageId, state }: { lineageId: string; state: LineageState }) {
  const { t, locale } = useLocale();
  const formatNumber = (value: number) => value.toLocaleString(locale);
  const closed = state === 'Closed';
  const guards = useLoad(() => getEffectiveGuards({ lineageId }), [lineageId], { live: ['lineage.', 'mission.', 'freeze.'], enabled: !closed });
  const counters = closed ? [] : lineageCounters(t, guards.data, formatNumber);
  if (counters.length === 0) return null;
  return (
    <FieldCard title={t('How close it is to its limits')} testID="lineage-counters">
      {counters.map((counter) => {
        const used = guardShare(counter.limit);
        return (
          <View key={counter.setting} style={styles.counter} testID={`lineage-counter-${counter.setting}`}>
            <AppText variant="label">{counter.text}</AppText>
            <View style={styles.bar}><ProgressBar percent={(used?.share ?? 0) * 100} label={counter.text} color={used?.level === 'reached' ? 'danger' : used?.level === 'near' ? 'warning' : 'info'} /></View>
          </View>
        );
      })}
    </FieldCard>
  );
}

function findingTone(finding: Finding): StatusTone {
  if (!isUnsettledFinding(finding)) return finding.disposition === 'Fixed' ? 'success' : 'skipped';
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
  return (
    <BottomSheet open title={t('Finding')} onClose={onClose} closeLabel={t('Close')} testID="finding-sheet">
      <AppText variant="subheading">{findingOutcome(t, now)}</AppText>
      <AppText variant="caption" muted>{t(FINDING_SEVERITY_TEXT[now.severity])}</AppText>
      {findingPlace(now) ? <AppText variant="mono" selectable>{findingPlace(now)}</AppText> : null}
      <AppText selectable>{now.scenario}</AppText>
      <Field label={t('Raised by')} value={now.authorEmployeeName ?? t('A person')} />
      {now.requiredFix ? <Field label={t('What would settle it')} value={now.requiredFix} /> : null}
      {now.evidence ? <Field label={t('What it points to')} value={now.evidence} /> : null}
      {now.dispositionReason ? <Field label={t('Why')} value={now.dispositionReason} /> : null}
      {now.commitHash ? <Field label={t('Commit')} value={now.commitHash} mono /> : null}
      {now.verificationEvidence ? <Field label={t('What was checked')} value={now.verificationEvidence} /> : null}
      {dispute?.decision ? <Field label={t('Decided by {{name}}', { name: decidedBy ?? t('A person') })} value={[t(disputeDecisionText(dispute.decision) ?? ''), dispute.decisionReason].filter(Boolean).join('. ')} testID="finding-decision" /> : null}
      {history.data && history.data.events.length > 0 ? (
        <View testID="finding-history">
          <AppText variant="label" accessibilityRole="header">{t('History')}</AppText>
          {history.data.events.map((event) => <AppText key={event.id} variant="caption" muted>{`${formatDateTime(event.createdUtc)}: ${t(FINDING_ACT_TEXT[event.act] ?? event.act)}`}</AppText>)}
        </View>
      ) : history.error ? <AppText variant="caption" color="danger">{history.error}</AppText> : null}
      {now.subjectMissionId ? <Button label={t('Open Mission')} variant="secondary" onPress={() => { onClose(); router.push(`/missions/${encodeURIComponent(now.subjectMissionId!)}` as Href); }} /> : null}
    </BottomSheet>
  );
}

function FindingsCard({ found, total, onOpen, testID }: { found: Finding[]; total: number | null; onOpen: (finding: Finding) => void; testID: string }) {
  const { t, formatRelativeTime } = useLocale();
  const unsettled = found.filter(isUnsettledFinding).length;
  return (
    <FieldCard title={t('Findings')} testID={`${testID}-findings`}>
      <View style={styles.head}>
        <Icon name="search-circle" color="success" size={20} />
        <AppText variant="label">
          {total === null ? t('Loading...') : total === 0 ? t('The reviewers raised nothing here.') : unsettled === 0 && total <= PAGE ? t('{{count}} in all. Every one is settled.', { count: total }) : t('{{count}} in all, {{open}} not settled yet.', { count: total, open: unsettled })}
        </AppText>
      </View>
      {found.map((finding) => (
        <ResourceRow key={finding.id} title={findingTitle(finding)} subtitle={[finding.authorEmployeeName, findingPlace(finding)].filter(Boolean).join(', ')} badge={{ label: findingOutcome(t, finding), tone: findingTone(finding) }} meta={formatRelativeTime(finding.createdUtc)} onPress={() => onOpen(finding)} testID={`${testID}-finding-${finding.id}`} />
      ))}
      {total !== null && total > found.length ? <AppText variant="caption" muted style={styles.note}>{t('and {{count}} more', { count: total - found.length })}</AppText> : null}
    </FieldCard>
  );
}

/** What reviewers found in one mission and what became of it. Without any it takes no room. */
export function MissionFindings({ missionId }: { missionId: string }) {
  const { t } = useLocale();
  const [open, setOpen] = useState<Finding | null>(null);
  const findings = useLoad(() => enumerateFindings({ missionId, maxResults: PAGE }), [missionId], { live: FEEDBACK_EVENT_PREFIXES, fallbackError: t('The findings could not be read.') });
  const found = findings.data?.objects ?? [];
  if (found.length === 0) return null;
  return (
    <>
      <FindingsCard found={found} total={findings.data?.totalRecords ?? found.length} onOpen={setOpen} testID="mission" />
      {open ? <FindingSheet finding={open} dispute={null} decidedBy={null} onClose={() => setOpen(null)} /> : null}
    </>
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
  const findings = useLoad(() => enumerateFindings({ lineageId, maxResults: PAGE }), [lineageId], { live: FEEDBACK_EVENT_PREFIXES, fallbackError: t('The findings could not be read.') });
  const disputes = useLoad(() => enumerateDisputes({ lineageId, maxResults: PAGE }), [lineageId], { live: ['dispute.'], fallbackError: t('The disputes could not be read.') });
  const escalations = useLoad(() => enumerateEscalations({ lineageId, maxResults: PAGE }), [lineageId], { live: ['escalation.'], fallbackError: t('The questions could not be read.') });
  const found = findings.data?.objects ?? [];
  const argued = (disputes.data?.objects ?? []).filter((one) => one.state !== 'Cancelled');
  const asked = escalations.data?.objects ?? [];
  const names = useNames([...argued.flatMap((one) => [...disputeSides(one), one.decidedByEmployeeId]), ...asked.flatMap((one) => [one.employeeId, one.answeredByEmployeeId])]);
  const who = (employeeId?: string | null, userId?: string | null) => (employeeId ? names[employeeId] ?? employeeId : userId ? people.get(userId) ?? t('A person') : null);
  const inbox = (id: string) => router.push(`/inbox?item=${encodeURIComponent(id)}` as Href);
  const error = findings.error || disputes.error || escalations.error;

  const total = findings.data?.totalRecords ?? found.length;
  const disputeOf = (finding: Finding) => argued.find((one) => one.id === finding.id) ?? null;

  function askedRow(one: Escalation) {
    const asker = who(one.employeeId) ?? t('Unknown');
    const answer = escalationAnswerText(one);
    const subtitle = one.state === 'Answered' ? `${who(one.answeredByEmployeeId, one.answeredByUserId) ?? t('Somebody else')}: ${answer ?? '-'}` : t('{{name}} asks', { name: asker });
    return <ResourceRow key={one.id} title={one.question} subtitle={subtitle} badge={{ label: t(ESCALATION_STATE_TEXT[one.state]), tone: one.state === 'Open' ? 'warning' : 'skipped' }} meta={formatRelativeTime(one.createdUtc)} onPress={one.state === 'Open' && one.level === 'Person' ? () => inbox(one.id) : undefined} testID={`lineage-escalation-${one.id}`} />;
  }

  return (
    <View testID="lineage-feedback">
      {error ? <AppText color="danger" accessibilityRole="alert" style={styles.note}>{error}</AppText> : null}
      <FindingsCard found={found} total={findings.data ? total : null} onOpen={setOpen} testID="lineage" />
      {argued.length > 0 ? (
        <FieldCard title={t('Disputes')} testID="lineage-disputes">
          <PartHead icon="dispute" text={t('{{done}} of {{count}} decided', { done: argued.filter((one) => one.decision).length, count: argued.length })} />
          {argued.map((one) => (
            <ResourceRow
              key={one.id}
              title={one.subject}
              subtitle={one.decision ? [t('Decided by {{name}}', { name: who(one.decidedByEmployeeId, one.decidedByUserId) ?? t('A person') }), one.decisionReason].filter(Boolean).join(': ') : t('{{first}} and {{second}}', { first: who(one.author.employeeId) ?? t('A person'), second: who(one.addressee.employeeId) ?? t('A person') })}
              badge={{ label: t(disputeDecisionText(one.decision) ?? DISPUTE_STATE_TEXT[one.state]), tone: one.decision ? 'skipped' : 'warning' }}
              meta={formatRelativeTime(one.decidedUtc ?? one.createdUtc)}
              onPress={one.state === 'Open' && one.level === 'Person' ? () => inbox(one.id) : undefined}
              testID={`lineage-dispute-${one.id}`}
            />
          ))}
        </FieldCard>
      ) : null}
      {asked.length > 0 ? (
        <FieldCard title={t('Questions that went up')} testID="lineage-escalations">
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
