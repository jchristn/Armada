import { useCallback, useEffect, useRef, useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { getRuntimeLoginUsage, listHarbors, listRuntimeLoginCaptains, listRuntimeLogins } from '@dashboard/api/client';
import {
  HARNESS_RUNTIMES, LOGIN_ATTENTION_TEXT, LOGIN_STATUSES, loginAttention, loginHostLabel, loginIdentity, loginSecondary, loginUsageHeadline,
  runtimeLabel, runtimeLoginErrorDetail, runtimeLoginErrorText, type LoginUsageHeadline,
} from '@dashboard/lib/runtimeLogins';
import { emptyLoginFilters, loginListQuery, mapWithConcurrency, type LoginFilters } from '@dashboard/lib/loginsTab';
import type { Harbor, RuntimeLogin } from '@dashboard/types/models';
import { useSplitSelection } from '../../../components/app/useSplitSelection';
import { PagedList } from '../../../components/app/PagedList';
import { AppText, BottomSheet, Button, EmptyState, IconButton, SearchField, SelectField, SplitView } from '../../../components/ui';
import { errorMessage } from '../../../data/errors';
import { useLiveRefresh } from '../../../data/useLiveRefresh';
import { usePagedList } from '../../../data/usePagedList';
import { useLocale } from '../../../i18n/LocaleContext';
import { useTheme } from '../../../theme/ThemeContext';
import { MIN_TOUCH, spacing } from '../../../theme/typography';
import { LoginStatusBadge } from './LoginStatusBadge';
import { LoginUsageBars, loginUsageSpoken, loginUsageText } from './LoginUsageBars';
import { RuntimeLoginDetailScreen } from './RuntimeLoginDetailScreen';
import { captainCountText, loginRoute, loginStatusText } from './loginsModel';

/** Requests for per-row usage and captain counts in flight at once (the dashboard's bound). */
const ROW_CONCURRENCY = 4;

/** What a row has loaded about its login beyond the list itself. */
export interface LoginRowStats {
  usage: LoginUsageHeadline | null;
  usageFailed: boolean;
  captains: number | null;
}

/** Number of filters set in the filter sheet (the name search is not counted: it is on screen). */
export function activeLoginFilters(filters: LoginFilters): number {
  return (filters.runtime ? 1 : 0) + (filters.host ? 1 : 0) + (filters.status ? 1 : 0);
}

function LoginRow({ login, hostLabel, stats, selected, onPress }: {
  login: RuntimeLogin;
  hostLabel: string;
  stats: LoginRowStats | undefined;
  selected: boolean;
  onPress: () => void;
}) {
  const { t, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const identity = loginIdentity(login);
  const secondary = loginSecondary(login);
  const attention = loginAttention(login);
  const count = captainCountText(stats?.captains, t);
  const where = [runtimeLabel(login.runtime), hostLabel, count].filter(Boolean).join(' · ');
  const spoken = [
    identity, secondary, where, loginStatusText(login.status, t), login.active ? null : t('Inactive'),
    attention ? t(LOGIN_ATTENTION_TEXT[attention]) : null,
    loginUsageSpoken(loginUsageText(stats?.usage ?? null, { loading: !stats, failed: !!stats?.usageFailed }, t, formatRelativeTime)),
  ].filter(Boolean).join(', ');
  return (
    <Pressable
      testID={`login-row-${login.id}`}
      accessibilityRole="button"
      accessibilityLabel={spoken}
      accessibilityHint={t('Opens the login')}
      accessibilityState={{ selected }}
      onPress={onPress}
      style={({ pressed }) => [
        styles.row,
        { borderBottomColor: colors.border, backgroundColor: selected ? colors.surfaceRaised : pressed ? colors.background : colors.surface },
        selected ? { borderLeftWidth: 3, borderLeftColor: colors.primary } : null,
      ]}
    >
      <View style={styles.head}>
        <View style={styles.flex}>
          <AppText variant="label" style={styles.identity} selectable={false}>{identity}</AppText>
          {secondary ? <AppText variant="caption" muted>{secondary}</AppText> : null}
          <AppText variant="caption" muted>{where}</AppText>
        </View>
        <LoginStatusBadge status={login.status} active={login.active} />
      </View>
      <View>
        {attention && attention !== 'signedOut' && attention !== 'expired' ? (
          <AppText variant="caption" color="warning">{t(LOGIN_ATTENTION_TEXT[attention])}</AppText>
        ) : null}
        <LoginUsageBars headline={stats?.usage ?? null} loading={!stats} failed={!!stats?.usageFailed} testID={`login-usage-${login.id}`} />
      </View>
    </Pressable>
  );
}

/**
 * The Logins tab of the Captains hub (the dashboard's RuntimeLogins, 1.6.0): every vendor account captains run as,
 * one row per harness and host, with the account as the most prominent text, the harness, host and captain count,
 * the status as a labelled badge, and the five-hour and weekly limits left with their reset time. Search by name and
 * filter by harness, host and status (all on the server). A row opens the login (beside the list on tablets). Logins
 * are added where their host is: the dashboard, Helm (`armada runtime-login add`) or Harbor. Live on login, captain
 * and usage events.
 */
export function LoginsTab() {
  const { t } = useLocale();
  const selection = useSplitSelection(loginRoute);
  const [filters, setFilters] = useState<LoginFilters>(emptyLoginFilters);
  const [search, setSearch] = useState('');
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [stats, setStats] = useState<Map<string, LoginRowStats>>(new Map());
  const generation = useRef(0);

  // The name search waits for a pause in typing before it asks the server.
  useEffect(() => {
    const timer = setTimeout(() => setFilters((f) => (f.name === search ? f : { ...f, name: search })), 350);
    return () => clearTimeout(timer);
  }, [search]);

  useEffect(() => {
    let live = true;
    listHarbors().then((h) => { if (live) setHarbors(h ?? []); }).catch(() => { if (live) setHarbors([]); });
    return () => { live = false; };
  }, []);

  const list = usePagedList(
    async (pageNumber, pageSize) => {
      try {
        return await listRuntimeLogins(loginListQuery(filters, pageNumber, pageSize, 'name', 'asc'));
      } catch (err: unknown) {
        const detail = runtimeLoginErrorDetail(err);
        const known = detail ? runtimeLoginErrorText(detail.code) : null;
        throw new Error(known ? t(known) : errorMessage(err, t('Failed to load logins.')));
      }
    },
    (l: RuntimeLogin) => l.id,
    [filters.runtime, filters.host, filters.status, filters.name],
    25,
    t('Failed to load logins.'),
  );

  // Usage and captain counts per row, a few at a time. A live event starts a new generation: every shown row is read
  // again and answers from the previous generation are dropped; the old numbers stay until the new ones arrive.
  const requested = useRef<Set<string>>(new Set());
  const [tick, setTick] = useState(0);
  const seenTick = useRef(0);
  const ids = list.items.map((l) => l.id).join(',');
  useEffect(() => {
    if (seenTick.current !== tick) {
      seenTick.current = tick;
      generation.current += 1;
      requested.current = new Set();
    }
    const run = generation.current;
    const missing = list.items.filter((l) => !requested.current.has(l.id));
    if (missing.length === 0) return;
    for (const l of missing) requested.current.add(l.id);
    void mapWithConcurrency(missing, ROW_CONCURRENCY, async (login) => {
      let usage: LoginUsageHeadline | null = null;
      let usageFailed = false;
      let captains: number | null = null;
      try { usage = loginUsageHeadline((await getRuntimeLoginUsage(login.id)).snapshots, login.mode); } catch { usageFailed = true; }
      try { captains = (await listRuntimeLoginCaptains(login.id, 1, 1)).totalRecords ?? 0; } catch { captains = null; }
      if (run !== generation.current) return;
      setStats((m) => new Map(m).set(login.id, { usage, usageFailed, captains }));
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps -- rows are read when the set of shown logins or the generation changes
  }, [ids, tick]);
  useLiveRefresh(['login.', 'captain.', 'usage.'], () => {
    void list.reload();
    setTick((n) => n + 1);
  });

  const hostLabel = useCallback((login: RuntimeLogin) => loginHostLabel(login.harborId, harbors, t), [harbors, t]);
  const filtered = activeLoginFilters(filters) > 0 || !!filters.name.trim();

  const header = (
    <View>
      <View style={styles.toolbar}>
        <View style={styles.flex}>
          <SearchField value={search} onChangeText={setSearch} placeholder={t('Name contains...')} clearLabel={t('Clear')} testID="logins-search" />
        </View>
        <IconButton icon="options-outline" label={t('Filters')} onPress={() => setFiltersOpen(true)} badge={activeLoginFilters(filters) || undefined} testID="logins-filters" />
      </View>
      <AppText variant="caption" muted style={styles.intro}>{t('The vendor accounts captains run as: who each one is, whether it is signed in, and how much of its limits is left.')}</AppText>
    </View>
  );

  const master = (
    <View style={styles.fill} testID="logins-list">
      <PagedList
        state={list}
        header={header}
        keyExtractor={(l) => l.id}
        loadingLabel={t('Loading logins...')}
        emptyTitle={filtered ? t('No logins match the current filters.') : t('No logins yet: captains use the host default login. Add a login or discover existing ones.')}
        emptyMessage={filtered ? undefined : t('Logins are added on the login\'s host: from the dashboard\'s Logins tab, with armada runtime-login add, or in Harbor. They appear here as soon as they exist.')}
        testID="logins"
        renderItem={({ item }) => (
          <LoginRow login={item} hostLabel={hostLabel(item)} stats={stats.get(item.id)} selected={selection.selectedId === item.id} onPress={() => selection.select(item.id)} />
        )}
      />
    </View>
  );

  return (
    <View style={styles.fill}>
      <SplitView
        master={master}
        detail={selection.selectedId
          ? <RuntimeLoginDetailScreen key={selection.selectedId} id={selection.selectedId} embedded onRemoved={selection.clear} />
          : selection.isTablet ? <EmptyState icon="key-outline" title={t('Select an item to see its details.')} /> : null}
        onBack={selection.clear}
        backLabel={t('Back')}
      />
      <BottomSheet open={filtersOpen} title={t('Filters')} onClose={() => setFiltersOpen(false)} closeLabel={t('Close')} testID="logins-filter-sheet">
        <SelectField
          label={t('Harness')}
          value={filters.runtime}
          allowEmpty
          placeholder={t('Any')}
          options={HARNESS_RUNTIMES.map((r) => ({ value: r, label: runtimeLabel(r) }))}
          onChange={(runtime) => setFilters((f) => ({ ...f, runtime }))}
          closeLabel={t('Close')}
          testID="logins-filter-runtime"
        />
        <SelectField
          label={t('Host')}
          value={filters.host}
          allowEmpty
          placeholder={t('Any')}
          options={[{ value: 'admiral', label: t('Admiral host') }, ...harbors.map((h) => ({ value: h.id, label: h.name }))]}
          onChange={(host) => setFilters((f) => ({ ...f, host }))}
          closeLabel={t('Close')}
          testID="logins-filter-host"
        />
        <SelectField
          label={t('Status')}
          value={filters.status}
          allowEmpty
          placeholder={t('Any')}
          options={LOGIN_STATUSES.map((s) => ({ value: s, label: loginStatusText(s, t) }))}
          onChange={(status) => setFilters((f) => ({ ...f, status: status as LoginFilters['status'] }))}
          closeLabel={t('Close')}
          testID="logins-filter-status"
        />
        <Button label={t('Clear filters')} variant="ghost" onPress={() => { setFilters(emptyLoginFilters()); setSearch(''); }} testID="logins-filter-clear" />
      </BottomSheet>
    </View>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  flex: { flex: 1 },
  toolbar: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, paddingHorizontal: spacing.lg, paddingTop: spacing.sm },
  intro: { paddingHorizontal: spacing.lg, paddingBottom: spacing.sm },
  row: { minHeight: MIN_TOUCH + 8, paddingHorizontal: spacing.lg, paddingVertical: spacing.md, gap: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth },
  head: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.md },
  identity: { fontWeight: '700' },
});
