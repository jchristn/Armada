import type { ReactElement } from 'react';
import { StyleSheet, View } from 'react-native';
import { useAuth } from '../auth/AuthContext';
import { Banner } from '../components/ui/Banner';
import { EmptyState } from '../components/ui/States';
import { useLocale } from '../i18n/LocaleContext';
import { openExternalUrl } from '../lib/externalLinks';
import { contractMode } from './serverContract';
import { legacyRouteWorks } from './legacyRoutes';

/** How to update an Admiral. */
export const UPGRADE_URL = 'https://github.com/jchristn/Armada/blob/main/docs/UPGRADING.md';

/** The screens that carry the banner: the ones a person starts from. */
const BANNER_ROUTES = ['approvals', 'inbox', 'missions/index', 'more'];

/**
 * Around every screen of the tab stacks. Against a 2.0 Admiral it is the screen itself; against one on 1.x it is the
 * screen under a banner when that screen still works there, and otherwise a note that it needs a 2.0 Admiral.
 */
export function LegacyScreen({ routeName, children }: { routeName: string; children: ReactElement }) {
  const { contract } = useAuth();
  const { t } = useLocale();
  if (contractMode(contract) !== 'legacy') return children;
  const version = contract?.serverVersion ?? '1.x';
  if (!legacyRouteWorks(routeName)) {
    return (
      <View style={styles.fill} testID="needs-new-admiral">
        <EmptyState
          icon="cloud-upload-outline"
          title={t('This screen needs a 2.0 Admiral')}
          message={t('This server runs Armada {{version}}. Until it is updated, you can approve and deny requests here, and follow missions and voyages.', { version })}
          actionLabel={t('How to update the server')}
          onAction={() => void openExternalUrl(UPGRADE_URL)}
        />
      </View>
    );
  }
  return (
    <View style={styles.fill}>
      {BANNER_ROUTES.includes(routeName) ? (
        <Banner
          testID="legacy-admiral-banner"
          tone="warning"
          title={t('This server runs Armada {{version}}', { version })}
          message={t('This app is made for Armada 2.0. Requests, missions and voyages work; everything else needs the server to be updated.')}
        />
      ) : null}
      <View style={styles.fill}>{children}</View>
    </View>
  );
}

const styles = StyleSheet.create({ fill: { flex: 1 } });
