import { StyleSheet, View } from 'react-native';
import { openPortalPage, type AccountBlock } from '../../auth/portal';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { AppText, Button, Icon } from '../ui';

/**
 * Shown in place of the sign-in form when the password was right but the account's tenant is suspended or scheduled
 * for deletion (a 403 with AccountState). Suspended links to the portal's Subscription page; PendingDeletion links to
 * its Data page, where the deletion can be cancelled. Without a portal URL only the explanation is shown.
 */
export function SuspendedAccount({ block, onBack }: { block: AccountBlock; onBack: () => void }) {
  const { t } = useLocale();
  const deleting = block.state === 'PendingDeletion';
  const page = deleting ? 'data' : 'subscription';
  return (
    <View style={styles.wrap} testID="sign-in-account-blocked">
      <View accessibilityRole="alert" accessibilityLiveRegion="assertive" style={styles.message}>
        <Icon name={deleting ? 'trash-outline' : 'lock-closed-outline'} color="danger" size={32} />
        <AppText variant="heading" accessibilityRole="header" style={styles.center} testID="sign-in-account-blocked-title">
          {deleting ? t('This account is scheduled for deletion') : t('This account is suspended')}
        </AppText>
        <AppText style={styles.center}>
          {deleting
            ? t('Signing in is turned off while the account waits to be deleted.')
            : t('Signing in is turned off for this account.')}
        </AppText>
        {block.reason ? (
          <AppText muted style={styles.center} testID="sign-in-account-blocked-reason">
            {t('Reason: {{reason}}', { reason: block.reason })}
          </AppText>
        ) : null}
        <AppText muted style={styles.center}>
          {block.portalUrl
            ? deleting
              ? t('The account owner can cancel the deletion on the account portal.')
              : t('The account owner can resolve this on the account portal.')
            : t('Contact the administrator of this server.')}
        </AppText>
      </View>
      {block.portalUrl ? (
        <Button
          testID="sign-in-account-blocked-portal"
          label={deleting ? t('Manage account data') : t('Review subscription')}
          icon="open-outline"
          accessibilityHint={t('Opens the account portal in your browser')}
          onPress={() => { void openPortalPage(block.portalUrl, page); }}
        />
      ) : null}
      <Button testID="sign-in-account-blocked-back" label={t('Back to sign in')} variant="ghost" onPress={onBack} />
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { gap: spacing.sm, marginBottom: spacing.lg },
  message: { alignItems: 'center', gap: spacing.sm, marginBottom: spacing.md },
  center: { textAlign: 'center' },
});
