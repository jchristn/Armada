import { StyleSheet, View } from 'react-native';
import type { AuthorityPreview, AuthorityPreviewLine, ExecutiveCaptains } from 'armada-ai-client/types/models';
import { PERMISSION_TEXT } from '@dashboard/lib/executives';
import { serverWords } from '@dashboard/lib/serverWords';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Banner } from '../ui/Banner';
import { Disclosure } from '../ui/Disclosure';

function PermissionList({ title, text, lines }: { title: string; text?: string; lines: AuthorityPreviewLine[] }) {
  const { t } = useLocale();
  return (
    <View style={styles.group}>
      <AppText variant="label" accessibilityRole="header">{title}</AppText>
      {text ? <AppText variant="caption" muted>{text}</AppText> : null}
      {lines.map((line) => {
        const limits = (line.grants ?? []).flatMap((grant) => grant.limits.map((limit) => serverWords(t, { key: limit.textKey, params: limit.textParams }, limit.text))).join(' ');
        return (
          <View key={line.kind}>
            <AppText>{`\u2022 ${t(PERMISSION_TEXT[line.kind].name)}`}</AppText>
            {limits ? <AppText variant="caption" muted>{limits}</AppText> : null}
          </View>
        );
      })}
    </View>
  );
}

/** What an employee may do without asking, what it asks for first, and what its authority cannot stop (the dashboard's panel). */
export function AuthorityPreviewPanel({ preview, captains }: { preview: AuthorityPreview; captains?: ExecutiveCaptains }) {
  const { t } = useLocale();
  const allowed = preview.lines.filter((line) => line.withoutAsking);
  const anyway = preview.lines.filter((line) => !line.withoutAsking && line.captainsCanAnyway);
  const asks = preview.lines.filter((line) => !line.withoutAsking && !line.captainsCanAnyway && line.canBeGranted);
  const containment = preview.containment;
  return (
    <View style={styles.panel} testID="authority-preview">
      {captains && captains.supportApproval === 0 ? (
        <Banner
          tone="warning"
          title={captains.allowed === 0 ? t('No captain can run this executive yet.') : t('None of these captains can wait for your approval, so they cannot run an executive.')}
          message={t('Add a captain that uses one of these: {{runtimes}}.', { runtimes: captains.supportedRuntimes.join(', ') })}
        />
      ) : null}
      {allowed.length > 0 ? <PermissionList title={t('Without asking you')} lines={allowed} /> : (
        <View style={styles.group}>
          <AppText variant="label" accessibilityRole="header">{t('Without asking you')}</AppText>
          <AppText>{t('Nothing. It can read and suggest, and it asks before anything else.')}</AppText>
        </View>
      )}
      {asks.length > 0 ? <PermissionList title={t('Asks you first')} lines={asks} /> : null}
      {anyway.length > 0 ? <PermissionList title={t('Asks first, but a captain can get around it')} text={t('You have a captain that runs every command without asking. Such a captain can do this on its own computer whatever you choose here.')} lines={anyway} /> : null}
      {containment ? (
        <View style={styles.group}>
          <AppText variant="label" accessibilityRole="header">{t('What protects your computer')}</AppText>
          <AppText>{serverWords(t, { key: containment.protectsKey, params: null }, containment.protects)}</AppText>
          <AppText variant="caption" muted>{serverWords(t, { key: containment.reasonKey, params: containment.reasonParams }, containment.reason)}</AppText>
          {containment.recommendation ? <AppText>{serverWords(t, { key: containment.recommendationKey, params: null }, containment.recommendation)}</AppText> : null}
        </View>
      ) : null}
      {preview.notCovered.length > 0 ? (
        <Disclosure title={t('What these choices do not cover')}>
          {preview.notCovered.map((text) => <AppText key={text} variant="caption">{`\u2022 ${t(text)}`}</AppText>)}
        </Disclosure>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({ panel: { gap: spacing.md }, group: { gap: spacing.xs } });
