import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import type { Proposal, StandingAllowPreview } from 'armada-ai-client/types/models';
import { permissionName, scopeText } from '@dashboard/lib/approvals';
import { useNames } from '../../approvals/names';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { SelectField } from '../ui/SelectSheet';

const DAY_MS = 86400000;

type Ends = 'never' | '1' | '7' | '30';

/** Shows what "approve and allow from now on" would permit, as narrow as the act, before the person confirms it. */
export function AllowSheet({ open, proposal, allow, onConfirm, onClose }: {
  open: boolean;
  proposal: Proposal;
  allow: StandingAllowPreview;
  onConfirm: (expiresUtc: string | null) => void;
  onClose: () => void;
}) {
  const { t } = useLocale();
  const [ends, setEnds] = useState<Ends>('never');
  const names = useNames(allow.scopes.map((scope) => scope.value));
  return (
    <BottomSheet open={open} title={t('Approve and allow from now on')} onClose={onClose} closeLabel={t('Cancel')} testID="allow-sheet">
      <View style={styles.body}>
        {proposal.summaryText ? <AppText>{proposal.summaryText}</AppText> : null}
        <AppText>{t('It does this now, and does not ask you again for what is listed here.')}</AppText>
        <AppText testID="allow-what">{`${allow.employeeName}: ${permissionName(t, allow.kind) || allow.kindText}`}</AppText>
        <AppText testID="allow-where">{scopeText(t, allow.scopes, (scope) => names[scope.value])}</AppText>
        <AppText muted>{t('Requests like this so far: {{approved}} approved, {{denied}} denied.', { approved: allow.approvedBefore, denied: allow.deniedBefore })}</AppText>
        <AppText muted>{t('You can take this back at any time on the page of {{name}}, under Permissions.', { name: allow.employeeName })}</AppText>
        <SelectField<Ends>
          label={t('Until')}
          value={ends}
          onChange={setEnds}
          closeLabel={t('Close')}
          options={[{ value: 'never', label: t('Until you take it back') }, { value: '1', label: t('1 day') }, { value: '7', label: t('1 week') }, { value: '30', label: t('30 days') }]}
          testID="allow-until"
        />
        <AppText variant="caption" muted>{t('You confirm this with your face, your fingerprint or your password.')}</AppText>
      </View>
      <Button label={t('Approve and allow')} onPress={() => onConfirm(ends === 'never' ? null : new Date(Date.now() + Number(ends) * DAY_MS).toISOString())} testID="allow-confirm" />
      <Button label={t('Cancel')} variant="ghost" onPress={onClose} />
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ body: { gap: spacing.md, marginBottom: spacing.md } });
