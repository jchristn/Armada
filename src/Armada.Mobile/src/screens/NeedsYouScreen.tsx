import { useRouter, type Href } from 'expo-router';
import { useEffect, useMemo, useState } from 'react';
import { Pressable, RefreshControl, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { dismissInboxNotices } from 'armada-ai-client';
import type { InboxItem, WebSocketMessage } from 'armada-ai-client/types/models';
import { CLI_PERMISSION_EVENT_PREFIX } from '@dashboard/lib/cliPermissions';
import { sortInbox, inboxItemKey, isApprovalKind } from '@dashboard/lib/inboxKinds';
import { useNames } from '../approvals/names';
import { AsideSection } from '../components/approvals/AsideSection';
import { DecisionStatus } from '../components/approvals/DecisionStatus';
import { AttentionCard } from '../components/insights/AttentionCard';
import { NeedsYouCard } from '../components/approvals/NeedsYouCard';
import { AppText, Banner, Button, EmptyState, ErrorState, IconButton, LoadingState, SegmentedControl } from '../components/ui';
import { SelectField } from '../components/ui/SelectSheet';
import { useLegacyServer } from '../contract/legacy/server';
import { useLocale } from '../i18n/LocaleContext';
import { notificationHref, useNotifications } from '../notifications/NotificationContext';
import { useApprovals } from '../notifications/ApprovalsContext';
import { useSocket } from '../socket/SocketContext';
import { useTheme } from '../theme/ThemeContext';
import { radius, spacing } from '../theme/typography';

/** Recent unread alerts listed under the inbox (the dashboard's Needs You page shows eight). */
const RECENT_ALERTS = 8;

/** Events of questions, disputes and freezes, whose cards appear and leave at once. */
const FEEDBACK_EVENTS = ['escalation.', 'question.', 'dispute.', 'freeze.'];

/** Items drawn at once; the list grows as the person asks for more. */
const PAGE_SIZE = 20;

export type InboxShow = 'all' | 'decisions' | 'problems' | 'notices';

type Tier = 'Decision' | 'Problem' | 'Notice';

/** The tier each filter shows. */
const SHOWN_TIER: Record<Exclude<InboxShow, 'all'>, Tier> = { decisions: 'Decision', problems: 'Problem', notices: 'Notice' };

/** Pure: the filter a link asks for, by `?show=` or by the tier that the figures of a brief name. */
export function inboxShow(show: string | undefined, tier?: string): InboxShow {
  const named = (Object.keys(SHOWN_TIER) as (keyof typeof SHOWN_TIER)[]).find((key) => key === show || SHOWN_TIER[key] === tier);
  return named ?? 'all';
}

const TIERS: readonly { tier: Tier; title: string; testID: string }[] = [
  { tier: 'Decision', title: 'Waiting for your approval', testID: 'inbox-decisions' },
  { tier: 'Problem', title: 'Needs intervention', testID: 'inbox-problems' },
  { tier: 'Notice', title: 'Good to know', testID: 'inbox-notices' },
];

/** Pure: whether an item waits for an answer, is a problem to fix, or only tells something. Older Admirals send no tier. */
export function tierOf(item: Pick<InboxItem, 'tier' | 'kind'>): Tier {
  if (item.tier === 'Decision' || item.tier === 'Problem' || item.tier === 'Notice') return item.tier;
  return isApprovalKind(item.kind) ? 'Decision' : 'Problem';
}

/**
 * Needs You (the dashboard's /inbox): everything that waits for an answer or a fix from this person, with the answers
 * given in place, and what became of each answer given on this device. Requests come first, then problems, then
 * notices; they can be narrowed to one of these and to one executive. Unread alerts follow. Live: the list reloads on
 * socket activity (immediately for requests) and on pull to refresh. The item a notification names comes first, alone, so
 * it can be answered without looking for it. Otherwise the top says what the week took and what has waited the longest.
 */
export function NeedsYouScreen({ initialShow = 'all', initialExecutiveId = null, itemId = null }: { initialShow?: InboxShow; initialExecutiveId?: string | null; itemId?: string | null }) {
  const { t, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const router = useRouter();
  const legacy = useLegacyServer();
  const { items, loaded, error, refresh, decisions, dismissDecision } = useApprovals();
  const { subscribe } = useSocket();
  const { notifications, markRead, markAllRead, pushToast } = useNotifications();
  const [refreshing, setRefreshing] = useState(false);
  const [pulls, setPulls] = useState(0);
  const [show, setShow] = useState<InboxShow>(initialShow);
  const [executiveId, setExecutiveId] = useState(initialExecutiveId ?? '');
  const [visible, setVisible] = useState(PAGE_SIZE);

  // A link with another filter into the mounted screen applies it.
  const [seen, setSeen] = useState(`${initialShow}|${initialExecutiveId ?? ''}`);
  if (seen !== `${initialShow}|${initialExecutiveId ?? ''}`) {
    setSeen(`${initialShow}|${initialExecutiveId ?? ''}`);
    setShow(initialShow);
    setExecutiveId(initialExecutiveId ?? '');
  }

  const executiveIds = useMemo(() => [...new Set([...items.map((item) => item.executiveId ?? ''), executiveId].filter(Boolean))], [items, executiveId]);
  const names = useNames(executiveIds);
  const shown = useMemo(() => {
    const matching = sortInbox(items).filter((item) => (show === 'all' || tierOf(item) === SHOWN_TIER[show]) && (!executiveId || item.executiveId === executiveId));
    return TIERS.flatMap(({ tier }) => matching.filter((item) => tierOf(item) === tier));
  }, [items, show, executiveId]);
  const named = itemId ? items.find((item) => (item.id ?? item.entityId) === itemId) ?? null : null;
  const rest = named ? shown.filter((item) => item !== named) : shown;
  const page = rest.slice(0, visible);
  const unreadAlerts = useMemo(() => notifications.filter((n) => !n.read).slice(0, RECENT_ALERTS), [notifications]);

  // A request or a held wake appears or is answered elsewhere: reload so its card appears or disappears now.
  useEffect(() => subscribe((msg: WebSocketMessage) => {
    if (typeof msg.type !== 'string') return;
    if (msg.type.startsWith(CLI_PERMISSION_EVENT_PREFIX) || msg.type === 'proposal.changed' || msg.type === 'release.approval' || msg.type.startsWith('wake.') || FEEDBACK_EVENTS.some((prefix) => (msg.type as string).startsWith(prefix))) void refresh();
  }), [subscribe, refresh]);

  // A notification names an item that the last poll may not have: read again before saying that it is gone.
  const [readFor, setReadFor] = useState<string | null>(null);
  useEffect(() => {
    if (!itemId) return undefined;
    let mounted = true;
    void refresh().then(() => { if (mounted) setReadFor(itemId); });
    return () => { mounted = false; };
  }, [itemId, refresh]);

  const onChanged = () => { void refresh(); };

  async function dismissNotices(rows: InboxItem[]) {
    try {
      await dismissInboxNotices({ ids: rows.map((item) => item.id).filter((id): id is string => !!id) });
      await refresh();
    } catch (err: unknown) {
      pushToast('error', err instanceof Error && err.message ? err.message : t('Action failed.'));
    }
  }

  return (
    <SafeAreaView edges={['left', 'right']} style={[styles.fill, { backgroundColor: colors.background }]} testID="inbox">
      <ScrollView
        contentContainerStyle={styles.content}
        keyboardShouldPersistTaps="handled"
        refreshControl={<RefreshControl refreshing={refreshing} tintColor={colors.primary} onRefresh={async () => { setRefreshing(true); setPulls((n) => n + 1); await refresh(); setRefreshing(false); }} />}
      >
        <View style={styles.column}>
          <AppText muted style={styles.subtitle}>{t('Everything across the fleet that is waiting on a decision or intervention from you.')}</AppText>
          {itemId && (named || readFor === itemId) ? (
            <View testID="inbox-named">
              {named
                ? <NeedsYouCard key={itemId} item={named} onChanged={onChanged} />
                : decisions.some((decision) => decision.itemId === itemId) ? null : <AppText style={styles.subtitle} accessibilityLiveRegion="polite">{t('What the notification was about no longer waits for an answer.')}</AppText>}
            </View>
          ) : null}
          {itemId || legacy ? null : <AttentionCard refreshToken={pulls} showEmpty={false} testID="inbox-attention" />}
          <View style={styles.filters}>
            <SegmentedControl<InboxShow>
              label={t('Show')}
              value={show}
              onChange={(next) => { setShow(next); setVisible(PAGE_SIZE); }}
              options={[
                { value: 'all', label: t('All'), testID: 'inbox-show-all' },
                { value: 'decisions', label: t('Requests'), testID: 'inbox-show-decisions' },
                { value: 'problems', label: t('Problems'), testID: 'inbox-show-problems' },
                { value: 'notices', label: t('Notices'), testID: 'inbox-show-notices' },
              ]}
            />
            {executiveIds.length > 0 ? (
              <SelectField
                label={t('Executive')}
                value={executiveId}
                onChange={(next) => { setExecutiveId(next); setVisible(PAGE_SIZE); }}
                closeLabel={t('Close')}
                options={[{ value: '', label: t('All') }, ...executiveIds.map((id) => ({ value: id, label: names[id] ?? id }))]}
                testID="inbox-executive"
              />
            ) : null}
          </View>

          {decisions.length > 0 ? (
            <View testID="inbox-answers">
              <AppText variant="subheading" muted accessibilityRole="header" style={styles.sectionTitle}>{t('Your answers')}</AppText>
              {decisions.map((decision) => (
                <View key={decision.key} style={[styles.answer, { backgroundColor: colors.surface, borderColor: colors.border }]}>
                  <View style={styles.flex}>
                    <AppText variant="label" numberOfLines={2}>{decision.title}</AppText>
                    <DecisionStatus decision={decision} />
                    <AppText variant="caption" muted>{formatRelativeTime(new Date(decision.atMs).toISOString())}</AppText>
                  </View>
                  {decision.phase !== 'sending' && decision.phase !== 'checking'
                    ? <IconButton icon="close" label={t('Dismiss')} color="textMuted" onPress={() => dismissDecision(decision.key)} testID={`decision-dismiss-${decision.itemId}`} />
                    : null}
                </View>
              ))}
            </View>
          ) : null}

          {error && loaded ? (
            <View testID="inbox-stale">
              <Banner tone="warning" title={t('Needs You could not be read. This is the last known list.')} message={error} />
              <Button label={t('Retry')} variant="secondary" onPress={() => void refresh()} testID="inbox-stale-retry" />
            </View>
          ) : null}
          {!loaded ? (
            error
              ? <ErrorState title={t('Failed to load inbox.')} message={error} retryLabel={t('Retry')} onRetry={() => void refresh()} />
              : <LoadingState label={t('Loading...')} />
          ) : shown.length === 0 && !(error && items.length === 0) ? (
            items.length === 0
              ? <EmptyState icon="checkmark-done-outline" title={t('You are all caught up.')} message={t('Nothing needs your attention right now.')} />
              : <EmptyState icon="funnel-outline" title={t('Nothing matches this filter.')} actionLabel={t('Show all')} onAction={() => { setShow('all'); setExecutiveId(''); }} />
          ) : null}

          {TIERS.map(({ tier, title, testID }) => {
            const rows = page.filter((item) => tierOf(item) === tier);
            if (rows.length === 0) return null;
            return (
              <View key={tier} accessibilityLabel={t(title)} testID={testID}>
                <AppText variant="subheading" muted accessibilityRole="header" style={styles.sectionTitle}>{`${t(title)} (${rest.filter((item) => tierOf(item) === tier).length})`}</AppText>
                {rows.map((item, i) => <NeedsYouCard key={inboxItemKey(item, i)} item={item} onChanged={onChanged} />)}
                {tier === 'Notice' && rows.some((item) => item.id) ? <Button label={t('Dismiss these notices')} variant="ghost" onPress={() => void dismissNotices(rows)} testID="inbox-dismiss-notices" /> : null}
              </View>
            );
          })}
          {rest.length > page.length ? <Button label={t('Load more')} variant="ghost" onPress={() => setVisible((n) => n + PAGE_SIZE)} testID="inbox-more" /> : null}

          {loaded && !legacy ? <AsideSection /> : null}

          {unreadAlerts.length > 0 ? (
            <View testID="approvals-alerts">
              <View style={styles.alertsHead}>
                <AppText variant="subheading" muted accessibilityRole="header" style={styles.flex}>{t('Recent alerts')}</AppText>
                <Button label={t('Mark all read')} variant="ghost" onPress={markAllRead} accessibilityHint={t('Mark all notifications as read')} style={styles.noMargin} />
              </View>
              {unreadAlerts.map((n) => {
                const href = notificationHref(n);
                return (
                  <Pressable
                    key={n.id}
                    accessibilityRole={href ? 'link' : 'button'}
                    accessibilityLabel={[n.title, n.message, formatRelativeTime(n.timestampUtc)].filter(Boolean).join(', ')}
                    onPress={() => { markRead(n.id); if (href) router.push(href as Href); }}
                    style={({ pressed }) => [styles.alert, { backgroundColor: colors.surface, borderColor: colors.border, opacity: pressed ? 0.75 : 1 }]}
                  >
                    <AppText variant="label" color={href ? 'primary' : 'text'}>{n.title}</AppText>
                    <AppText variant="caption" muted numberOfLines={2}>{n.message}</AppText>
                    <AppText variant="caption" muted>{formatRelativeTime(n.timestampUtc)}</AppText>
                  </Pressable>
                );
              })}
            </View>
          ) : null}
        </View>
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  flex: { flex: 1, gap: spacing.xs },
  content: { paddingVertical: spacing.lg, flexGrow: 1 },
  column: { width: '100%', maxWidth: 820, alignSelf: 'center' },
  subtitle: { marginHorizontal: spacing.lg, marginBottom: spacing.md },
  filters: { marginHorizontal: spacing.md },
  answer: { flexDirection: 'row', alignItems: 'flex-start', borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, marginHorizontal: spacing.md, marginBottom: spacing.sm },
  sectionTitle: { marginHorizontal: spacing.lg, marginBottom: spacing.sm, marginTop: spacing.sm, textTransform: 'uppercase' },
  alertsHead: { flexDirection: 'row', alignItems: 'center', marginHorizontal: spacing.lg, marginTop: spacing.md },
  alert: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, padding: spacing.md, marginHorizontal: spacing.md, marginBottom: spacing.sm, gap: 2 },
  noMargin: { marginBottom: 0 },
});
