import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { getCredentialApprovals, updateCredentialApprovals } from 'armada-ai-client';
import type { Credential, CredentialKind, LendableApproval, LentApproval } from 'armada-ai-client/types/models';
import { useNames } from '../../approvals/names';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

/** What each kind lets the agent approve. The English text is the translation key. */
const APPROVAL_LABELS: Record<LendableApproval, string> = {
  Proposal: 'Approve proposals',
  Deployment: 'Approve deployments',
  MissionReview: 'Approve mission reviews',
  CommandRequest: 'Allow single commands',
};

/** What a token of each kind may do. The English text is the translation key. */
const KIND_TEXT: Record<CredentialKind, string> = {
  Session: 'A signed-in person on one device. It may do what the person may do.',
  Personal: 'For your own scripts and the CLI. It may do what you may do, except what needs a signed-in person.',
  Harness: 'For an agent such as Claude Code or Codex. It may do less than you: approvals stay with you unless you lend them.',
  Harbor: 'For one computer that runs Harbor. It can connect that Harbor and nothing else.',
  Provisioning: 'For the service that signs people up on a hosted Admiral. It may manage tenants, users and their tokens.',
};

/**
 * What a token may do: the rule for its kind and the approvals lent to it, which can be taken back here. Lending an
 * approval and everything that shows the token itself is done in the dashboard. Mounted only while open.
 */
export function LentApprovalsSheet({ credential, readOnly, onClose }: { credential: Credential; readOnly: boolean; onClose: () => void }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const lends = credential.kind === 'Harness';
  const lent = useLoad(() => getCredentialApprovals(credential.id), [credential.id], { enabled: lends, fallbackError: t('The list could not be loaded.') });
  const approvals = lent.data?.approvals ?? [];
  const names = useNames(approvals.map((item) => item.vesselId));

  async function takeBack(item: LentApproval) {
    setBusy(true);
    setError('');
    try {
      const kept = approvals.filter((other) => other !== item);
      lent.setData(await updateCredentialApprovals(credential.id, kept.map(({ kind, vesselId, expiresUtc }) => ({ kind, vesselId: vesselId ?? null, expiresUtc: expiresUtc ?? null }))));
    } catch (err: unknown) {
      setError(errorText(err, t('The change could not be saved.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <BottomSheet open title={t('What {{name}} may do', { name: credential.name || credential.id })} onClose={onClose} closeLabel={t('Close')} testID="credential-permissions">
      <View style={styles.body}>
        <AppText>{t(KIND_TEXT[credential.kind])}</AppText>
        {error || lent.error ? <AppText color="danger" accessibilityRole="alert">{error || lent.error}</AppText> : null}
        {lends && lent.data ? (
          <>
            <AppText variant="label" accessibilityRole="header">{t('Approvals lent to {{name}}', { name: credential.name || credential.id })}</AppText>
            {approvals.length === 0 ? <AppText muted>{t('Nothing is lent. The agent must ask you for every approval.')}</AppText> : approvals.map((item) => (
              <View key={`${item.kind}:${item.vesselId ?? ''}`} style={styles.item}>
                <AppText>{t(APPROVAL_LABELS[item.kind] ?? item.kind)}</AppText>
                <AppText variant="caption" muted>
                  {[
                    item.vesselId ? names[item.vesselId] ?? item.vesselId : t('Every vessel'),
                    item.expiresUtc ? `${t('Expires')}: ${formatDateTime(item.expiresUtc)}` : t('Until you take it back'),
                    `${t('Last used')}: ${item.lastUsedUtc ? formatRelativeTime(item.lastUsedUtc) : t('Never')}`,
                  ].join(', ')}
                </AppText>
                {!readOnly ? <Button label={t('Take back')} variant="secondary" onPress={() => void takeBack(item)} disabled={busy} testID={`credential-take-back-${item.kind}`} /> : null}
              </View>
            ))}
          </>
        ) : null}
        <AppText variant="caption" muted>{t('A phone never shows the token itself. Create, replace or reveal a token in the dashboard on a computer.')}</AppText>
      </View>
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ body: { gap: spacing.md }, item: { gap: spacing.xs } });
