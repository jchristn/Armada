import { enumerateSecrets } from 'armada-ai-client';
import type { Secret, SecretKind } from 'armada-ai-client/types/models';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { usePagedLoad } from '../activity/usePagedLoad';

/** English words for each kind; the text is the translation key. */
export const SECRET_KIND_TEXT: Record<SecretKind, string> = {
  Token: 'Token', Password: 'Password', SigningKey: 'Signing key', WebhookSecret: 'Webhook secret', PeerCredential: 'Peer credential', RegistryKey: 'Registry key', File: 'File', KeyPair: 'Key pair', Other: 'Other',
};

/** Settings > Vault: the secrets by name and kind. A phone never shows a value, and no row here opens or changes one. */
export function VaultTab() {
  const { t, formatRelativeTime } = useLocale();
  const secrets = usePagedLoad((page) => enumerateSecrets(page), [], { fallbackError: t('The secrets could not be read.') });
  return (
    <ResourceList<Secret>
      testID="vault"
      items={secrets.items}
      keyOf={(secret) => secret.id}
      header={<AppText variant="caption" muted style={resourceStyles.pad}>{t('The names of the secrets Armada keeps. Values are never shown on a phone: add, change or reveal one in the dashboard.')}</AppText>}
      renderItem={(secret) => (
        <ResourceRow
          title={secret.name}
          subtitle={[t(SECRET_KIND_TEXT[secret.kind] ?? secret.kind), secret.description, secret.valueSetUtc ? t('Value set {{time}}', { time: formatRelativeTime(secret.valueSetUtc) }) : null].filter(Boolean).join(' \u2022 ')}
          badge={secret.hasValue ? null : { label: t('No value'), tone: 'warning' }}
          testID={`secret-${secret.name}`}
        />
      )}
      loading={secrets.loading}
      error={secrets.error}
      onRetry={() => void secrets.reload()}
      refreshing={secrets.refreshing}
      onRefresh={() => void secrets.refresh()}
      onEndReached={secrets.loadMore}
      hasMore={secrets.hasMore}
      loadingMore={secrets.loadingMore}
      emptyTitle={t('The vault holds no secrets.')}
    />
  );
}
