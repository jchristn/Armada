import { useEffect, useRef, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { getInboxItem } from 'armada-ai-client';
import type { InboxItemDetail, Proposal } from 'armada-ai-client/types/models';
import { proposalRuleText, whoCanAnswerText, whyYouText } from '@dashboard/lib/approvals';
import { prettyJson } from '@dashboard/lib/askFormat';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { decideApproval, type ApprovalOptions } from '../../approvals/actions';
import { isOpen, isPendingProposal } from '../../approvals/decisions';
import { useNames } from '../../approvals/names';
import { organizationRequestKind } from '../../approvals/organizationRequests';
import { useAuth } from '../../auth/AuthContext';
import { useLegacyServer } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { CodeBlock } from '../ask/CodeBlock';
import { statusTone } from '../ask/statusTone';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { Disclosure } from '../ui/Disclosure';
import { StatusBadge } from '../ui/StatusBadge';
import { AllowSheet } from './AllowSheet';
import { DecisionStatus } from './DecisionStatus';
import { DenySheet } from './DenySheet';
import { OrganizationRequestDetails } from './OrganizationRequestDetails';
import { SnoozeButton } from './SnoozeButton';

export interface ProposalCardProps {
  proposal: Proposal;
  /** The proposal as the server returned it after an answer. */
  onDecided?: (proposal: Proposal) => void;
  /** The answer was refused while the proposal still waits, for example because it changed since it was read: read it again. */
  onRefused?: () => void;
  /** Compact mode for a message that only tells the outcome. */
  compact?: boolean;
  /** Show the exact arguments expanded (Needs You, where the card is out of its conversation). */
  argumentsOpen?: boolean;
  /** The item with who may answer and what allowing would permit, when the caller has read it. */
  detail?: InboxItemDetail;
}

function Fact({ label, text, testID }: { label: string; text: string; testID?: string }) {
  return (
    <View testID={testID}>
      <AppText variant="caption" muted>{label}</AppText>
      <AppText>{text}</AppText>
    </View>
  );
}

/**
 * Something an employee wants to do and may not without an answer: who asks, for what, why this person is asked, what the
 * employee recommends, which permission is missing, and the peer whose task waits for the answer; a hire or retune request also shows what it would hire or change.
 * Approve, deny with an optional reason, approve and allow from now on, or snooze. Nothing runs until somebody approves, and the card says what became of the answer.
 */
export function ProposalCard({ proposal, onDecided, onRefused, compact, argumentsOpen, detail: given }: ProposalCardProps) {
  const { t, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const { user } = useAuth();
  const { decide, decisionFor } = useApprovals();
  const { pushToast } = useNotifications();
  const legacy = useLegacyServer();
  const [detail, setDetail] = useState<InboxItemDetail | null>(given ?? null);
  const [denying, setDenying] = useState(false);
  const [allowing, setAllowing] = useState(false);
  const pending = isPendingProposal(proposal);
  const decision = decisionFor(INBOX_KINDS.askProposal, proposal.id);

  const mounted = useRef(true);
  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; };
  }, []);

  // Who else may answer and what allowing it would permit come with the item, not with the conversation.
  useEffect(() => {
    if (!pending || legacy || compact || given) return undefined;
    let active = true;
    getInboxItem(proposal.id).then((found) => { if (active && found) setDetail(found); }).catch(() => { /* the card shows what the conversation knows */ });
    return () => { active = false; };
  }, [proposal.id, pending, legacy, compact, given]);

  const full = { ...proposal, approvers: detail?.proposal?.approvers ?? proposal.approvers, reasonText: detail?.proposal?.reasonText ?? proposal.reasonText, missingKind: detail?.proposal?.missingKind ?? proposal.missingKind, reason: detail?.proposal?.reason ?? proposal.reason, missingPlace: detail?.proposal?.missingPlace ?? proposal.missingPlace };
  const allow = detail?.options.some((option) => option.name === 'approve_and_allow') ? detail.proposal?.standingAllow ?? null : null;
  const names = useNames([full.employeeId]);
  const who = allow?.employeeName ?? (full.employeeId ? names[full.employeeId] : null);
  const why = whyYouText(t, full.approvers, user?.user?.id);
  const others = whoCanAnswerText(full.approvers, user?.user?.id);
  const missing = full.reason ? proposalRuleText(t, full) : null;

  const status = String(proposal.status || '');
  const normalized = status.toLowerCase();
  const args = prettyJson(proposal.argumentsText);
  const outcome = prettyJson(proposal.resultText);
  const accent = pending ? colors.warning : normalized === 'failed' ? colors.danger : normalized === 'executed' ? colors.success : colors.border;
  const title = proposal.summaryText || proposal.toolName;
  const busy = isOpen(decision);

  async function answer(approve: boolean, options: ApprovalOptions = {}) {
    const result = await decide({
      kind: INBOX_KINDS.askProposal,
      itemId: proposal.id,
      title,
      path: proposal.conversationId ? `/conversations/${encodeURIComponent(proposal.conversationId)}` : null,
      done: options.allow ? t('Approved "{{title}}" and allowed it from now on.', { title }) : approve ? t('Approved "{{title}}".', { title }) : t('Denied "{{title}}".', { title }),
      send: () => decideApproval({ kind: 'proposal', proposalId: proposal.id, conversationId: proposal.conversationId || null, argumentsBasis: proposal.argumentsBasis ?? null }, approve ? 'approve' : 'deny', options),
    });
    // Approved, but what it asked for could not be done. In Needs You the card is gone by now.
    if (result?.proposal?.status === 'Failed') pushToast('error', `${title}: ${result.proposal.errorText || t('The action failed.')}`);
    if (result?.proposal?.id && mounted.current) onDecided?.(result.proposal);
    else if (!result && mounted.current) onRefused?.();
  }

  return (
    <View
      testID={`confirm-card-${proposal.id}`}
      accessibilityLabel={t('Action: {{tool}}', { tool: title })}
      style={[styles.card, { borderColor: accent, backgroundColor: colors.surface }, compact ? styles.compact : null]}
    >
      <View style={styles.header}>
        <AppText variant="label" style={styles.who}>{pending ? (who && !others ? t('{{name}} asks for your approval', { name: who }) : t('Approval needed')) : t('Action')}</AppText>
        <StatusBadge label={t(status || 'Unknown')} tone={statusTone(status)} />
      </View>

      {proposal.summaryText ? <AppText>{proposal.summaryText}</AppText> : <AppText variant="mono">{proposal.toolName}</AppText>}

      {pending && !compact ? (
        <>
          {detail?.waitingPeerName ? <Fact label={t('Who is waiting')} text={t('{{name}}, an agent from outside. Its task goes on once this is answered.', { name: detail.waitingPeerName })} testID={`proposal-peer-${proposal.id}`} /> : null}
          <OrganizationRequestDetails proposal={proposal} />
          {full.reasonText ? <Fact label={t('What it recommends, in its own words')} text={full.reasonText} testID={`proposal-reason-${proposal.id}`} /> : null}
          {missing ? <Fact label={t('Why it needs you')} text={missing} testID={`proposal-missing-${proposal.id}`} /> : null}
          {why ? <Fact label={t('Why you are asked')} text={why} testID={`proposal-why-${proposal.id}`} /> : null}
          {others ? <Fact label={t('Who can answer')} text={others} testID={`proposal-who-${proposal.id}`} /> : null}
          {proposal.filesChanged ? <AppText variant="caption" muted>{t('{{files}} files changed, {{added}} lines added, {{removed}} removed', { files: proposal.filesChanged, added: proposal.linesAdded ?? 0, removed: proposal.linesRemoved ?? 0 })}</AppText> : null}
        </>
      ) : null}

      {args ? (
        <Disclosure title={t('Exact arguments')} initiallyOpen={argumentsOpen && !organizationRequestKind(proposal.toolName)} testID={`confirm-args-${proposal.id}`}>
          <AppText variant="mono" muted>{proposal.toolName}</AppText>
          <CodeBlock text={args} />
        </Disclosure>
      ) : null}

      {pending ? (
        <View style={styles.pending}>
          <AppText variant="caption" muted>
            {proposal.expiresUtc
              ? t('Nothing runs until you approve. Expires {{time}}.', { time: formatRelativeTime(proposal.expiresUtc) })
              : t('Nothing runs until you approve.')}
          </AppText>
          <DecisionStatus decision={decision} />
          <View style={styles.actions}>
            {!legacy ? <SnoozeButton kind={INBOX_KINDS.askProposal} itemId={proposal.id} title={title} disabled={busy} /> : null}
            <Button label={t('Deny')} variant="secondary" onPress={() => (legacy ? void answer(false) : setDenying(true))} disabled={busy} accessibilityHint={title} testID={`proposal-deny-${proposal.id}`} style={styles.action} />
            <Button label={t('Approve')} onPress={() => void answer(true)} disabled={busy} busy={busy} accessibilityHint={title} testID={`proposal-approve-${proposal.id}`} style={styles.action} />
          </View>
          {allow ? <Button label={t('Approve and allow from now on')} variant="ghost" onPress={() => setAllowing(true)} disabled={busy} accessibilityHint={title} testID={`proposal-allow-${proposal.id}`} style={styles.action} /> : null}
        </View>
      ) : null}

      {normalized === 'approved' ? <AppText variant="caption" muted>{t('Approved. Running now...')}</AppText> : null}
      {normalized === 'rejected' ? <AppText variant="caption" muted>{t('Denied. Nothing was run.')}</AppText> : null}
      {normalized === 'stale' ? <AppText variant="caption" muted>{proposal.errorText || t('Things changed since it was asked. Nothing was run.')}</AppText> : null}
      {normalized === 'expired' ? <AppText variant="caption" muted>{t('Expired without running.')}</AppText> : null}
      {proposal.decisionReason ? <AppText variant="caption">{t('Reason: {{text}}', { text: proposal.decisionReason })}</AppText> : null}
      {normalized === 'executed' ? (
        <View style={styles.outcome}>
          <AppText variant="caption" color="success">
            {proposal.executedUtc ? t('Ran {{time}}.', { time: formatRelativeTime(proposal.executedUtc) }) : t('Ran successfully.')}
          </AppText>
          {outcome ? (
            <Disclosure title={t('Result')}>
              <CodeBlock text={outcome} />
            </Disclosure>
          ) : null}
        </View>
      ) : null}
      {normalized === 'failed' ? (
        <AppText variant="caption" color="danger" accessibilityRole="alert">{proposal.errorText || t('The action failed.')}</AppText>
      ) : null}

      <DenySheet open={denying} onDeny={(reason) => void answer(false, reason ? { comment: reason } : {})} onClose={() => setDenying(false)} />
      {allow ? <AllowSheet open={allowing} proposal={proposal} allow={allow} onConfirm={(expiresUtc) => { setAllowing(false); void answer(true, { allow: { expiresUtc } }); }} onClose={() => setAllowing(false)} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  card: { borderWidth: 1, borderLeftWidth: 4, borderRadius: radius.md, padding: spacing.md, gap: spacing.sm },
  compact: { padding: spacing.sm },
  header: { flexDirection: 'row', alignItems: 'center', flexWrap: 'wrap', gap: spacing.sm },
  who: { flexShrink: 1 },
  pending: { gap: spacing.sm },
  actions: { flexDirection: 'row', gap: spacing.sm, justifyContent: 'flex-end', flexWrap: 'wrap' },
  action: { minWidth: 110, marginBottom: 0 },
  outcome: { gap: spacing.xs },
});
