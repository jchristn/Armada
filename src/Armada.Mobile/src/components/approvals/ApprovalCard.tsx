import { useRouter, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { answerInboxItem, getInboxItem, getMission, isApiStatus, settlePropagation } from 'armada-ai-client';
import type { CliPermissionRequest, InboxItem, InboxItemDetail, InboxSeverity, ModelAlertSuggestedAction, Proposal } from 'armada-ai-client/types/models';
import { inboxItemHref } from '@dashboard/lib/conversationQuestions';
import { inboxItemDetail, inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { CLI_PERMISSION_KIND, inboxActionLabel, INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { inboxAnswers } from '@dashboard/lib/inboxAnswers';
import { isPendingRequest } from '@dashboard/lib/cliPermissions';
import { approvalTargetFromInboxItem, decideApproval, interventionFor, runIntervention, type ApprovalTarget, type Intervention } from '../../approvals/actions';
import { isOpen } from '../../approvals/decisions';
import { legacyPendingProposal } from '../../contract/legacy/requests';
import { isLegacyServer, opensHere } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { appPathFromLink } from '../../navigation/deepLinks';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import type { Palette } from '../../theme/palette';
import { CliPermissionCard } from '../cliPermissions/CliPermissionCard';
import { CliPermissionCountdown } from '../cliPermissions/CliPermissionCountdown';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { ConfirmDialog } from '../ui/ConfirmDialog';
import { StatusBadge } from '../ui/StatusBadge';
import { DecisionStatus } from './DecisionStatus';
import { ProposalCard } from './ProposalCard';
import { ReleaseApprovalBody } from './ReleaseApprovalCard';
import { ReviewSheet, type ReviewVerdict } from './ReviewSheet';
import { PlanSlices } from '../plan/PlanSlices';
import { SnoozeButton } from './SnoozeButton';

export function severityColor(severity: InboxSeverity): keyof Palette {
  if (severity === 'Critical') return 'danger';
  if (severity === 'Warning') return 'warning';
  return 'border';
}

interface ApprovalCardProps {
  item: InboxItem;
  /** Something changed on the server (a decision was made): reload the inbox. */
  onChanged: () => void;
}

/** The item's page in the app (the inbox href is a dashboard path). */
function itemPath(item: InboxItem): string | null {
  return appPathFromLink(inboxItemHref(item));
}

/** Header shared by every inbox card: title, detail, severity, and the link to the item's page. */
function ItemHeader({ item, openLabel }: { item: InboxItem; openLabel?: string }) {
  const { t } = useLocale();
  const router = useRouter();
  const path = itemPath(item);
  // A mission item names its vessel and employee, so that a failure says where it happened and whose work it was.
  const where = [
    item.vesselName ? `${t('Vessel')} ${item.vesselName}` : null,
    item.employeeName ? `${t('Employee')} ${item.employeeName}` : null,
  ].filter(Boolean).join(' · ');
  return (
    <View style={styles.head}>
      <View style={styles.headText}>
        <AppText variant="label">{inboxItemTitle(t, item)}</AppText>
        {item.detail ? <AppText variant="caption" muted>{inboxItemDetail(t, item)}</AppText> : null}
        {where ? <AppText variant="caption" muted>{where}</AppText> : null}
      </View>
      <StatusBadge label={t(item.severity)} tone={item.severity === 'Critical' ? 'error' : item.severity === 'Warning' ? 'warning' : 'info'} />
      {path && path !== '/inbox' && openLabel && opensHere(path) ? (
        <AppText variant="caption" color="primary" accessibilityRole="link" onPress={() => router.push(path as Href)} style={styles.open}>{openLabel}</AppText>
      ) : null}
    </View>
  );
}

/** Snooze for an item that can be put aside; nothing for one that cannot, or on an older Admiral. */
export function ItemSnooze({ item, disabled }: { item: InboxItem; disabled: boolean }) {
  const { t } = useLocale();
  return item.id && !isLegacyServer() ? <SnoozeButton kind={item.kind} itemId={item.id} title={inboxItemTitle(t, item)} disabled={disabled} /> : null;
}

/** The answer given to an item from this card, and the way to give one. */
export function useItemDecision(item: InboxItem, itemId: string) {
  const { t } = useLocale();
  const { decide, decisionFor } = useApprovals();
  const decision = decisionFor(item.kind, itemId);
  return {
    decision,
    busy: isOpen(decision),
    decide: <T,>(done: string, send: () => Promise<T>) => decide({ kind: item.kind, itemId, title: inboxItemTitle(t, item), path: itemPath(item), done, send }),
  };
}

/** Something an employee proposed, with everything needed to answer it. A run's proposal has no conversation. */
function ProposalApproval({ item, target, onChanged }: { item: InboxItem; target: Extract<ApprovalTarget, { kind: 'proposal' }>; onChanged: () => void }) {
  const { t } = useLocale();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [detail, setDetail] = useState<InboxItemDetail | undefined>(undefined);
  const [state, setState] = useState<'loading' | 'failed' | 'gone' | 'ready'>('loading');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    const read = async (): Promise<Proposal | null> => {
      if (isLegacyServer()) {
        return target.conversationId ? legacyPendingProposal(target.conversationId, target.proposalId) : null;
      }
      const found = await getInboxItem(target.proposalId);
      if (active) setDetail(found);
      return found.proposal ?? null;
    };
    read()
      .then((found) => { if (active) { setProposal(found); setState(found ? 'ready' : 'gone'); } })
      .catch((err: unknown) => { if (active) setState(isApiStatus(err, 404) || isApiStatus(err, 409) ? 'gone' : 'failed'); });
    return () => { active = false; };
  }, [target.conversationId, target.proposalId, attempt]);

  return (
    <View style={styles.inner}>
      <ItemHeader item={item} openLabel={target.conversationId ? inboxActionLabel(t, item) : t('Open|verb')} />
      {proposal ? (
        <ProposalCard proposal={proposal} detail={detail} onDecided={(next) => { setProposal(next); onChanged(); }} onRefused={() => setAttempt((n) => n + 1)} argumentsOpen />
      ) : state === 'loading' ? (
        <AppText variant="caption" muted>{t('Loading...')}</AppText>
      ) : state === 'gone' ? (
        <AppText variant="caption" muted>{t('This no longer waits for an answer.')}</AppText>
      ) : (
        <>
          <AppText variant="caption" color="danger" accessibilityRole="alert">{t('This request could not be read.')}</AppText>
          <Button label={t('Try again')} variant="secondary" onPress={() => { setState('loading'); setAttempt((n) => n + 1); }} style={styles.noMargin} />
        </>
      )}
    </View>
  );
}

/**
 * Whether a mission under review is a Plan stage, whose slices are what the person approves. When that cannot be read the
 * slices are asked for anyway, so a plan is never approved without a word that they are missing.
 */
function useIsPlan(missionId: string): boolean {
  const [plan, setPlan] = useState(false);
  useEffect(() => {
    let active = true;
    if (!isLegacyServer()) getMission(missionId).then((mission) => { if (active) setPlan(mission?.duty === 'Plan'); }).catch(() => { if (active) setPlan(true); });
    return () => { active = false; };
  }, [missionId]);
  return plan;
}

/** A mission review: Review opens the verdict sheet (feedback plus four verdicts). A plan shows its slices first. */
function ReviewApproval({ item, target, onChanged }: { item: InboxItem; target: Extract<ApprovalTarget, { kind: 'review' }>; onChanged: () => void }) {
  const { t } = useLocale();
  const { decision, busy, decide } = useItemDecision(item, target.missionId);
  const [open, setOpen] = useState(false);
  const title = item.entityName || item.title;
  const isPlan = useIsPlan(target.missionId);

  async function submit(verdict: ReviewVerdict) {
    setOpen(false);
    const done = verdict.decision === 'approve' ? t('Review approved for "{{title}}".', { title }) : t('Review denied for "{{title}}".', { title });
    if (await decide(done, () => decideApproval(target, verdict.decision, verdict.options))) onChanged();
  }

  return (
    <View style={styles.inner}>
      <ItemHeader item={item} openLabel={t('Open|verb')} />
      <CliPermissionCountdown expiresUtc={item.expiresUtc} active timeoutDecision={item.timeoutDecision ?? undefined} />
      {isPlan ? <PlanSlices missionId={target.missionId} /> : null}
      <DecisionStatus decision={decision} />
      <View style={styles.actions}>
        <ItemSnooze item={item} disabled={busy} />
        <Button label={t('Review mission')} onPress={() => setOpen(true)} disabled={busy} busy={busy} testID={`review-open-${target.missionId}`} style={styles.noMargin} />
      </View>
      <ReviewSheet open={open} title={t('Review: {{title}}', { title })} onSubmit={(v) => void submit(v)} onClose={() => setOpen(false)} />
    </View>
  );
}

/** A deployment approval: Approve / Deny, each confirmed with the dashboard's wording. */
function DeploymentApproval({ item, target, onChanged }: { item: InboxItem; target: Extract<ApprovalTarget, { kind: 'deployment_approval' }>; onChanged: () => void }) {
  const { t } = useLocale();
  const { decision, busy, decide } = useItemDecision(item, target.deploymentId);
  const [confirm, setConfirm] = useState<'approve' | 'deny' | null>(null);
  const label = inboxItemTitle(t, item);

  async function run(choice: 'approve' | 'deny') {
    setConfirm(null);
    const done = choice === 'approve' ? t('Approved "{{title}}".', { title: label }) : t('Denied "{{title}}".', { title: label });
    if (await decide(done, () => decideApproval(target, choice))) onChanged();
  }

  return (
    <View style={styles.inner}>
      <ItemHeader item={item} openLabel={inboxActionLabel(t, item)} />
      <DecisionStatus decision={decision} />
      <View style={styles.actions}>
        <ItemSnooze item={item} disabled={busy} />
        <Button label={t('Deny')} variant="secondary" onPress={() => setConfirm('deny')} disabled={busy} testID={`deployment-deny-${target.deploymentId}`} style={styles.noMargin} />
        <Button label={t('Approve')} onPress={() => setConfirm('approve')} disabled={busy} busy={busy} testID={`deployment-approve-${target.deploymentId}`} style={styles.noMargin} />
      </View>
      <ConfirmDialog
        open={confirm !== null}
        title={confirm === 'deny' ? t('Deny Deployment') : t('Approve Deployment')}
        message={confirm === 'deny' ? t('Deny "{{title}}" without executing it?', { title: label }) : t('Approve and execute "{{title}}"?', { title: label })}
        confirmLabel={confirm === 'deny' ? t('Deny') : t('Approve')}
        cancelLabel={t('Cancel')}
        danger={confirm === 'deny'}
        onConfirm={() => { if (confirm) void run(confirm); }}
        onCancel={() => setConfirm(null)}
        testID="deployment-confirm"
      />
    </View>
  );
}

/** A pending CLI permission request: the full card with its decision controls when the user may decide. */
function CliApproval({ item, onChanged }: { item: InboxItem; onChanged: () => void }) {
  const { t } = useLocale();
  const { busy } = useItemDecision(item, item.entityId ?? '');
  const [request, setRequest] = useState<CliPermissionRequest | null>(item.cliPermission ?? null);
  return (
    <View style={styles.inner}>
      <ItemHeader item={item} openLabel={inboxActionLabel(t, item)} />
      {request
        ? <CliPermissionCard request={request} showThread onDecided={(updated) => { setRequest(updated); if (!isPendingRequest(updated)) onChanged(); }} />
        : <CliPermissionCountdown expiresUtc={item.expiresUtc} active timeoutDecision={item.timeoutDecision ?? undefined} />}
      <View style={styles.actions}><ItemSnooze item={item} disabled={busy} /></View>
    </View>
  );
}

/** A release: everything its approval rests on, answered in place. */
function ReleaseItem({ item, approvalId, onChanged }: { item: InboxItem; approvalId: string; onChanged: () => void }) {
  const { t } = useLocale();
  const { busy } = useItemDecision(item, approvalId);
  return (
    <View style={styles.inner}>
      <ItemHeader item={item} openLabel={inboxActionLabel(t, item)} />
      <ReleaseApprovalBody approvalId={approvalId} title={inboxItemTitle(t, item)} path={itemPath(item)} onChanged={onChanged} />
      <View style={styles.actions}><ItemSnooze item={item} disabled={busy} /></View>
    </View>
  );
}

/** Questions of an executive: they are answered on their card in the conversation, where the executive goes on. */
function QuestionItem({ item }: { item: InboxItem }) {
  const { t } = useLocale();
  const router = useRouter();
  const path = itemPath(item);
  return (
    <View style={styles.inner}>
      <ItemHeader item={item} />
      <View style={styles.actions}>
        <ItemSnooze item={item} disabled={false} />
        {path ? <Button label={inboxActionLabel(t, item)} onPress={() => router.push(path as Href)} testID={`question-open-${item.entityId}`} style={styles.noMargin} /> : null}
      </View>
    </View>
  );
}

/** One item that waits on a decision, with its decision controls inline. */
export function ApprovalCard({ item, onChanged }: ApprovalCardProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const target = approvalTargetFromInboxItem(item);
  let body;
  if (item.kind === CLI_PERMISSION_KIND) body = <CliApproval item={item} onChanged={onChanged} />;
  else if (item.kind === INBOX_KINDS.question) body = <QuestionItem item={item} />;
  else if (target?.kind === 'proposal') body = <ProposalApproval item={item} target={target} onChanged={onChanged} />;
  else if (target?.kind === 'review') body = <ReviewApproval item={item} target={target} onChanged={onChanged} />;
  else if (target?.kind === 'deployment_approval') body = <DeploymentApproval item={item} target={target} onChanged={onChanged} />;
  else if (target?.kind === 'release_approval') body = <ReleaseItem item={item} approvalId={target.approvalId} onChanged={onChanged} />;
  else body = <View style={styles.inner}><ItemHeader item={item} openLabel={inboxActionLabel(t, item)} /></View>;
  return (
    <View testID={`approval-${item.kind}-${item.entityId ?? ''}`} style={[styles.card, { backgroundColor: colors.surface, borderColor: colors.border, borderLeftColor: colors[severityColor(item.severity)] }]}>
      {body}
    </View>
  );
}

/** The options that the one-tap fixes of a failed landing and a failed mission already cover. */
const OWN_ANSWERS = ['retry_landing', 'restart'];

/** One fix of an item: its button, the question before it runs, and what it says when it is done. */
interface ItemFix {
  key: string;
  action: string;
  confirm: string;
  done: string;
  danger: boolean;
  disabledReason?: string | null;
  send: () => Promise<unknown>;
}

/** One problem or notice: what happened, a link to its page, its one-tap fixes, and Snooze. */
export function InterventionCard({ item, onChanged }: ApprovalCardProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const { decision, busy, decide } = useItemDecision(item, item.id ?? item.entityId ?? '');
  const [confirming, setConfirming] = useState<ItemFix | null>(null);
  const title = inboxItemTitle(t, item);
  const intervention = interventionFor(item);

  const labels: Record<Intervention['kind'], { action: string; confirm: string; done: string }> = {
    retry_landing: { action: t('Retry landing'), confirm: t('Retry landing "{{title}}"?', { title }), done: t('Landing retried for "{{title}}".', { title }) },
    restart_mission: { action: t('Restart mission'), confirm: t('Restart "{{title}}"?', { title }), done: t('Restarted "{{title}}".', { title }) },
    stop_captain: { action: t('Stop captain'), confirm: t('Stop "{{title}}"?', { title }), done: t('Stopped "{{title}}".', { title }) },
  };
  const fixes: ItemFix[] = intervention
    ? [{ key: 'run', ...labels[intervention.kind], danger: intervention.kind !== 'retry_landing', send: async () => { await runIntervention(intervention); return true; } }]
    : item.kind === INBOX_KINDS.modelAlert && item.id && !isLegacyServer()
      ? (item.modelAlert?.suggestedActions ?? []).map((action: ModelAlertSuggestedAction) => ({
          key: action.action, action: t(action.label), confirm: t(action.description), done: t('Applied "{{action}}".', { action: t(action.label) }), danger: false,
          disabledReason: action.available ? null : action.unavailableReason ?? t('Not available'),
          send: () => answerInboxItem(item.id!, { option: 'apply', choice: action.action }),
        }))
      : item.kind === INBOX_KINDS.propagationLeft && item.entityId
        ? [{ key: 'settle', action: t('These are taken care of'), confirm: t('Say this after the repositories were updated, or when they do not need it.'), done: t('Closed. Needs You no longer lists them.'), danger: false, send: () => settlePropagation(item.entityId!) }]
        : [];
  // Every other option the item declares.
  if (item.id) {
    for (const answer of inboxAnswers(t, item, OWN_ANSWERS)) {
      fixes.push({ key: answer.option, action: answer.label, confirm: answer.question, done: t('Answered "{{title}}".', { title }), danger: answer.danger, send: () => answerInboxItem(item.id!, { option: answer.option }) });
    }
  }

  async function run(fix: ItemFix) {
    setConfirming(null);
    if (await decide(fix.done, fix.send)) onChanged();
  }

  return (
    <View testID={`intervention-${item.kind}-${item.entityId ?? ''}`} style={[styles.card, { backgroundColor: colors.surface, borderColor: colors.border, borderLeftColor: colors[severityColor(item.severity)] }]}>
      <View style={styles.inner}>
        <ItemHeader item={item} openLabel={t('Open|verb')} />
        {item.kind === INBOX_KINDS.keyExpiry ? <AppText variant="caption">{t('Replace the key on a computer. A key is never typed or shown on a phone.')}</AppText> : null}
        <DecisionStatus decision={decision} />
        <View style={styles.actions}>
          <ItemSnooze item={item} disabled={busy} />
          {fixes.map((fix) => (
            <Button key={fix.key} label={fix.action} variant="secondary" onPress={() => setConfirming(fix)} busy={busy} disabled={busy || !!fix.disabledReason} accessibilityHint={fix.disabledReason ?? undefined} testID={`intervention-${fix.key}-${item.entityId ?? ''}`} style={styles.noMargin} />
          ))}
        </View>
      </View>
      {confirming ? (
        <ConfirmDialog
          open
          title={confirming.action}
          message={confirming.confirm}
          confirmLabel={confirming.action}
          cancelLabel={confirming.key === 'cancel' ? t('Keep it') : t('Cancel')}
          danger={confirming.danger}
          onConfirm={() => void run(confirming)}
          onCancel={() => setConfirming(null)}
          testID="intervention-confirm"
        />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  card: { borderWidth: StyleSheet.hairlineWidth, borderLeftWidth: 4, borderRadius: radius.md, marginHorizontal: spacing.md, marginBottom: spacing.sm },
  inner: { padding: spacing.md, gap: spacing.sm },
  head: { flexDirection: 'row', alignItems: 'flex-start', flexWrap: 'wrap', gap: spacing.sm },
  headText: { flex: 1, minWidth: 180, gap: 2 },
  open: { paddingVertical: spacing.xs },
  actions: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', gap: spacing.sm },
  noMargin: { marginBottom: 0 },
});
