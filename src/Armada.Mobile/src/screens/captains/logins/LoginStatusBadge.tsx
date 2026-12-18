import { StyleSheet, View } from 'react-native';
import type { RuntimeLoginStatus } from 'armada-ai-client/types/models';
import { StatusBadge } from '../../../components/ui';
import { useLocale } from '../../../i18n/LocaleContext';
import { spacing } from '../../../theme/typography';
import { loginBadgeTone, loginStatusText } from './loginsModel';

/**
 * A login's status as a labelled badge (the text carries the meaning, so color is never the only signal), plus an
 * Inactive badge for a drained login.
 */
export function LoginStatusBadge({ status, active = true, testID }: { status: RuntimeLoginStatus; active?: boolean; testID?: string }) {
  const { t } = useLocale();
  return (
    <View style={styles.row} testID={testID}>
      <StatusBadge label={loginStatusText(status, t)} tone={loginBadgeTone(status)} />
      {active ? null : <StatusBadge label={t('Inactive')} tone="skipped" />}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.xs },
});
