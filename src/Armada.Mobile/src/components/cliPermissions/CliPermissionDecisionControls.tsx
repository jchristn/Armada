import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import type { CliPermissionRequest, CliPermissionRuleScope } from 'armada-ai-client/types/models';
import { bypassWarning } from '@dashboard/lib/cliPermissions';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { decideApproval, type ApprovalOptions } from '../../approvals/actions';
import { isOpen } from '../../approvals/decisions';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { DecisionStatus } from '../approvals/DecisionStatus';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { ConfirmDialog } from '../ui/ConfirmDialog';
import { Button } from '../ui/Button';
import { SelectField, type SelectOption } from '../ui/SelectSheet';
import { TextField } from '../ui/TextField';

interface CliPermissionDecisionControlsProps {
  request: CliPermissionRequest;
  /** Called with the updated request (the server's copy when it returns one). */
  onDecided?: (updated: CliPermissionRequest) => void;
  /** What the buttons act on (spoken as their hint). */
  describedBy?: string;
}

/**
 * Allow once / Allow and remember / Allow for this conversation / Deny for a pending CLI permission request (the
 * dashboard's CliPermissionDecisionControls). Allow and remember (only when the caller may create rules) opens a sheet
 * to edit the allow-rule pattern, prefilled with the suggested rule, and pick its scope; Allow for this conversation
 * (the admin owner of the conversation) confirms the Bypass warning first; Deny takes an optional message the captain
 * sees. Decisions go through the decision ledger, so the card says whether each was sent, waits or failed.
 */
export function CliPermissionDecisionControls({ request, onDecided, describedBy }: CliPermissionDecisionControlsProps) {
  const { t } = useLocale();
  const { decide, decisionFor } = useApprovals();
  const decision = decisionFor(INBOX_KINDS.cliPermission, request.id);
  const busy = isOpen(decision);
  const title = [request.toolName, request.summaryText].filter(Boolean).join(': ') || request.id;
  const [rememberOpen, setRememberOpen] = useState(false);
  const [denyOpen, setDenyOpen] = useState(false);
  const [conversationOpen, setConversationOpen] = useState(false);
  const [pattern, setPattern] = useState('');
  const [scope, setScope] = useState<CliPermissionRuleScope>('Captain');
  const [message, setMessage] = useState('');

  async function answer(approve: boolean, options: ApprovalOptions = {}) {
    const result = await decide({
      kind: INBOX_KINDS.cliPermission,
      itemId: request.id,
      title,
      path: request.conversationId ? `/conversations/${encodeURIComponent(request.conversationId)}` : null,
      done: approve ? t('Approved "{{title}}".', { title }) : t('Denied "{{title}}".', { title }),
      send: () => decideApproval({ kind: 'cli_permission', requestId: request.id }, approve ? 'approve' : 'deny', options),
    });
    if (result?.cliPermission) onDecided?.(result.cliPermission);
  }

  function openRemember() {
    setPattern(request.suggestedRule || request.toolName || '');
    setScope(request.captainId ? 'Captain' : request.vesselId ? 'Vessel' : 'Global');
    setRememberOpen(true);
  }

  function confirmRemember() {
    const trimmed = pattern.trim();
    if (!trimmed) return;
    setRememberOpen(false);
    void answer(true, { remember: { pattern: trimmed, scope } });
  }

  function confirmDeny() {
    const trimmed = message.trim();
    setDenyOpen(false);
    void answer(false, trimmed ? { comment: trimmed } : {});
  }

  const scopes: SelectOption<CliPermissionRuleScope>[] = [];
  if (request.captainId) scopes.push({ value: 'Captain', label: request.captainName ? t('Captain {{name}}', { name: request.captainName }) : t('This captain') });
  if (request.employeeId) scopes.push({ value: 'Employee', label: t('This employee') });
  if (request.vesselId) scopes.push({ value: 'Vessel', label: request.vesselName ? t('Vessel {{name}}', { name: request.vesselName }) : t('This vessel') });
  scopes.push({ value: 'Global', label: t('Everywhere (global)') });

  return (
    <View style={styles.wrap}>
      <View style={styles.row}>
        <Button
          label={t('Allow once')}
          onPress={() => void answer(true)}
          disabled={busy}
          busy={busy}
          accessibilityHint={describedBy}
          testID={`cli-allow-${request.id}`}
          style={styles.button}
        />
        {request.canRemember ? (
          <Button label={t('Allow and remember')} variant="secondary" onPress={openRemember} disabled={busy} accessibilityHint={describedBy} testID={`cli-remember-${request.id}`} style={styles.button} />
        ) : null}
        {request.canAllowForConversation ? (
          <Button label={t('Allow for this conversation')} variant="secondary" onPress={() => { setConversationOpen(true); }} disabled={busy} accessibilityHint={describedBy} testID={`cli-conversation-${request.id}`} style={styles.button} />
        ) : null}
        <Button label={t('Deny')} variant="danger" onPress={() => { setMessage(''); setDenyOpen(true); }} disabled={busy} accessibilityHint={describedBy} testID={`cli-deny-${request.id}`} style={styles.button} />
      </View>
      <DecisionStatus decision={decision} />

      <BottomSheet open={rememberOpen} title={t('Allow and remember')} onClose={() => setRememberOpen(false)} closeLabel={t('Cancel')} testID="cli-remember-sheet">
        <AppText muted style={styles.subtitle}>{t('Allows this call now and creates an allow rule so matching calls run without asking.')}</AppText>
        <TextField
          label={t('Rule pattern')}
          value={pattern}
          onChangeText={setPattern}
          autoCapitalize="none"
          autoCorrect={false}
          hint={t('Claude Code permission rule syntax, for example Bash(git status:*) or WebFetch(domain:example.com).')}
          testID="cli-remember-pattern"
        />
        <SelectField label={t('Remember for')} value={scope} options={scopes} onChange={setScope} closeLabel={t('Close')} testID="cli-remember-scope" />
        <Button label={t('Allow and create rule')} onPress={confirmRemember} disabled={!pattern.trim()} testID="cli-remember-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setRememberOpen(false)} />
      </BottomSheet>

      <ConfirmDialog
        open={conversationOpen}
        title={t('Allow for this conversation')}
        message={`${t('Allows this call now and switches this conversation to Bypass, so later CLI tool calls run without asking.')}\n\n${bypassWarning(t)}`}
        confirmLabel={t('Allow everything')}
        cancelLabel={t('Cancel')}
        danger
        onConfirm={() => { setConversationOpen(false); void answer(true, { forConversation: true }); }}
        onCancel={() => setConversationOpen(false)}
        testID="cli-conversation-confirm"
      />

      <BottomSheet open={denyOpen} title={t('Deny')} onClose={() => setDenyOpen(false)} closeLabel={t('Cancel')} testID="cli-deny-sheet">
        <AppText muted style={styles.subtitle}>{t('The captain is told the tool call was denied.')}</AppText>
        <TextField
          label={t('Optional message for the captain')}
          value={message}
          onChangeText={setMessage}
          multiline
          placeholder={t('e.g., Use the test script instead of deleting files.')}
          testID="cli-deny-message"
        />
        <Button label={t('Deny')} variant="danger" onPress={confirmDeny} testID="cli-deny-confirm" />
        <Button label={t('Cancel')} variant="ghost" onPress={() => setDenyOpen(false)} />
      </BottomSheet>
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { gap: spacing.xs },
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
  button: { marginBottom: 0 },
  subtitle: { marginBottom: spacing.md },
});
