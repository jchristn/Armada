import { StyleSheet, View } from 'react-native';
import { useRouter, type Href } from 'expo-router';
import { formatTokens } from '@dashboard/lib/tokenUsage';
import { API_EQUIVALENT_LABEL, API_EQUIVALENT_TOOLTIP, coveragePercent, formatCost } from '@dashboard/lib/usageCost';
import type { TokenUsageModelBreakdown, TokenUsageSummaryResult, UsageCost } from 'armada-ai-client/types/models';
import { FieldCard } from '../../components/resource/DetailParts';
import { AppText } from '../../components/ui/AppText';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { useLocale } from '../../i18n/LocaleContext';
import { openExternalUrl } from '../../lib/externalLinks';
import { useTheme } from '../../theme/ThemeContext';
import { spacing } from '../../theme/typography';

/** Model key of the "(other)" aggregate, as the dashboard names it. */
export const OTHER_MODELS_KEY = '(other)';

/** Model rows as the dashboard draws them: the listed models plus the "(other)" aggregate when present. */
export function costModelRows(data: TokenUsageSummaryResult | null): TokenUsageModelBreakdown[] {
  if (!data) return [];
  return [...(data.byModel || []), ...(data.otherModels ? [{ ...data.otherModels, model: OTHER_MODELS_KEY }] : [])];
}

function CostText({ cost }: { cost: UsageCost | null | undefined }) {
  const { t } = useLocale();
  const text = formatCost(cost);
  if (!text) return <AppText variant="caption" muted>{t('Not priced')}</AppText>;
  return (
    <View style={styles.costCell}>
      <AppText variant="caption">{text}</AppText>
      {cost?.partial ? <StatusBadge label={t('Partial')} tone="warning" /> : null}
    </View>
  );
}

function CostRow({ label, tokens, cost, testID }: { label: string; tokens: number; cost: UsageCost | null | undefined; testID?: string }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const text = formatCost(cost) ?? t('Not priced');
  return (
    <View style={[styles.row, { borderTopColor: colors.border }]} accessible accessibilityLabel={`${label}: ${formatTokens(tokens)} ${t('Tokens')}, ${t('Cost')} ${text}${cost?.partial ? `, ${t('Partial')}` : ''}`} testID={testID}>
      <AppText variant="label" numberOfLines={1} style={styles.flex}>{label}</AppText>
      <AppText variant="caption" muted style={styles.tokens}>{formatTokens(tokens)}</AppText>
      <CostText cost={cost} />
    </View>
  );
}

/**
 * Token Usage cost (the dashboard's UsageCostPanel): with Weathertop cost on, the API-equivalent cost by provider
 * and by model, the partial-coverage note, and the rate source with its last refresh; with cost off, one line that
 * points administrators to Server settings. Amounts come from the server; unpriced usage is never shown as zero.
 */
export function UsageCostCard({ data, isAdmin }: { data: TokenUsageSummaryResult | null; isAdmin: boolean }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  if (!data) return null;

  const rates = data.pricing;
  if (!rates || !data.cost) {
    return (
      <View style={styles.off} testID="usage-cost-off">
        <AppText variant="caption" muted>
          {t('Cost is not shown. An administrator can turn on Usage Cost (Weathertop) in Server settings to show the API-equivalent cost of this usage.')}
          {isAdmin ? (
            <>
              {' '}
              <AppText
                variant="caption"
                color="primary"
                accessibilityRole="link"
                onPress={() => router.push('/server' as Href)}
                testID="usage-cost-settings-link"
              >
                {t('Server settings')}
              </AppText>
            </>
          ) : null}
        </AppText>
      </View>
    );
  }

  const cost = data.cost;
  const waiting = !rates.retrievedUtc;
  const providers = data.costByProvider ?? [];
  const unpriced = cost.unpricedModels ?? [];
  const models = costModelRows(data);

  return (
    <FieldCard title={t(API_EQUIVALENT_LABEL)} testID="usage-cost-card">
      <View style={styles.inner}>
        <AppText variant="caption" muted>{t(API_EQUIVALENT_TOOLTIP)}</AppText>
        <View style={styles.attribution} testID="usage-cost-attribution">
          <AppText variant="caption" muted>
            {t('Prices from')}{' '}
            <AppText
              variant="caption"
              color="primary"
              accessibilityRole="link"
              accessibilityHint={t('Weathertop publishes AI provider rate cards. Armada fetches the rate cards and computes cost locally; usage is never sent to Weathertop.')}
              onPress={() => { void openExternalUrl(rates.sourceUrl); }}
            >
              Weathertop
            </AppText>
            {rates.retrievedUtc ? ` ${t('refreshed {{time}}', { time: formatDateTime(rates.retrievedUtc) })}` : ''}
          </AppText>
          {rates.state === 'Stale' ? <StatusBadge label={t('Stale')} tone="warning" /> : null}
        </View>
        {rates.state === 'Stale' ? <AppText variant="caption" muted>{t('The last refresh failed, so the previous rates are still in use.')}</AppText> : null}

        {waiting ? (
          <AppText variant="caption" muted testID="usage-cost-waiting">{t('Waiting for Weathertop rates. Cost appears after the first refresh.')}</AppText>
        ) : (
          <>
            {cost.basis === 'Mixed' ? <AppText variant="caption" muted>{t('Records whose harness reported a USD cost use that cost; the rest are estimated from published rates.')}</AppText> : null}
            {cost.basis === 'Reported' ? <AppText variant="caption" muted>{t('Every priced record uses the USD cost its harness reported.')}</AppText> : null}
            {cost.partial ? (
              <AppText variant="caption" color="warning" accessibilityRole="alert" testID="usage-cost-partial">
                {t('Partial: {{percent}}% of tokens could be priced. The total leaves out the rest rather than guessing.', { percent: coveragePercent(cost) })}
                {unpriced.length > 0 ? ` ${t('Not priced: {{models}}', { models: unpriced.join(', ') })}` : ''}
              </AppText>
            ) : null}
            <AppText variant="label" accessibilityRole="header">{t('Cost by provider')}</AppText>
            <View testID="usage-cost-providers">
              {providers.map((row) => (
                <CostRow key={row.provider} label={row.provider === 'unknown' ? t('Unknown provider') : row.provider} tokens={row.totalTokens} cost={row.cost} testID={`usage-cost-provider-${row.provider}`} />
              ))}
            </View>
            <AppText variant="label" accessibilityRole="header">{t('Cost by model')}</AppText>
            <View testID="usage-cost-models">
              {models.map((row) => (
                <CostRow key={row.model} label={row.model === OTHER_MODELS_KEY ? t('Other models') : row.model} tokens={row.totalTokens} cost={row.cost} testID={`usage-cost-model-${row.model}`} />
              ))}
            </View>
          </>
        )}
      </View>
    </FieldCard>
  );
}

const styles = StyleSheet.create({
  inner: { padding: spacing.md, gap: spacing.sm },
  off: { marginHorizontal: spacing.md, marginBottom: spacing.md },
  attribution: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', gap: spacing.xs },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, borderTopWidth: StyleSheet.hairlineWidth, paddingVertical: spacing.xs },
  flex: { flex: 1 },
  tokens: { minWidth: 56, textAlign: 'right' },
  costCell: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minWidth: 72, justifyContent: 'flex-end' },
});
