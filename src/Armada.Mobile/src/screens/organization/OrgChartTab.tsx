import { useMemo, useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { getInsightsOrganization, getOrganizationAdvice, getOrganizationTree } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import { jobTitle } from '@dashboard/lib/employees';
import { ADVICE_KIND_TEXT, adviceByEmployee } from '@dashboard/lib/organization';
import { nextWakeText } from '@dashboard/lib/standingOrders';
import { firstPassByEmployee, OrganizationHealth } from '../../components/insights/OrganizationHealth';
import { MasterDetail, useSelection } from '../../components/resource/Hub';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { Icon } from '../../components/ui/Icon';
import { useLocale } from '../../i18n/LocaleContext';
import { DUTY_EXPLANATION, dutyNames, employeeStatusBadge } from '../../lib/duties';
import { employeePath } from '../../navigation/hubLinks';
import { useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { MIN_TOUCH, spacing } from '../../theme/typography';
import { EmployeeDetailView } from './EmployeeDetail';
import { collapseOrgChart, orgChartGroups, orgChartRows, searchOrgChart, TOP_GROUP } from './orgChart';

/**
 * Organization > Org Chart: a glance at who reports to whom, as a read-only list grouped by manager. The top of the
 * organization is open and every manager's group starts collapsed; tapping a heading opens or closes it, and a search
 * shows every match. The place of an employee is changed on the employee's own page or on the dashboard; a retired
 * employee is not shown, because its reports moved on.
 */
export function OrgChartTab() {
  const { t, formatRelativeTime } = useLocale();
  const selection = useSelection(employeePath);
  const [search, setSearch] = useState('');
  const { data, loading, refreshing, error, reload, refresh } = useLoad(
    async () => orgChartRows((await fetchAllPages((page) => getOrganizationTree(page))).objects),
    [],
    { live: ['employee.'], fallbackError: t('Failed to load the organization.') },
  );
  // Advice (who has no work, who has nothing to run on) is a help: the chart shows without it.
  const advice = useLoad(async () => adviceByEmployee((await fetchAllPages((page) => getOrganizationAdvice(page))).objects), [], { live: ['employee.'] });
  // The numbers are a help too: each row shows without them.
  const insights = useLoad(() => getInsightsOrganization({ range: '7d', table: 'by_employee', limit: 500 }), [], { fallbackError: t('The numbers could not be read.') });
  const reviewed = useMemo(() => firstPassByEmployee(t, insights.data), [t, insights.data]);
  useReloadOnFocus(reload);
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(() => new Set([TOP_GROUP]));
  const rows = useMemo(() => (search.trim() ? searchOrgChart(data ?? [], search) : collapseOrgChart(data ?? [], expanded)), [data, search, expanded]);
  const groups = useMemo(() => orgChartGroups(data ?? []), [data]);
  const allOpen = groups.length > 0 && groups.every((key) => expanded.has(key));
  const toggle = (key: string) => setExpanded((current) => {
    const next = new Set(current);
    if (next.has(key)) next.delete(key);
    else next.add(key);
    return next;
  });

  const list = (
    <ResourceList
      testID="org-chart"
      items={rows}
      keyOf={(row) => row.key}
      loading={loading}
      error={error}
      onRetry={() => void reload()}
      refreshing={refreshing}
      onRefresh={() => { void insights.reload(); void refresh(); }}
      search={{ value: search, onChange: setSearch, placeholder: t('Search employees...') }}
      header={(
        <View>
          {search.trim() ? null : <OrganizationHealth insights={insights} />}
          <View style={styles.intro}>
            <AppText variant="caption" muted>{`${t('Every employee under the manager it reports to. Those at the top answer to a person.')} ${t('Tap a manager to show or hide its reports.')} ${t(DUTY_EXPLANATION)}`}</AppText>
            {groups.length > 1 && !search.trim() ? (
              <Button
                label={allOpen ? t('Collapse all') : t('Expand all')}
                variant="ghost"
                icon={allOpen ? 'contract-outline' : 'expand-outline'}
                onPress={() => setExpanded(allOpen ? new Set([TOP_GROUP]) : new Set(groups))}
                testID="org-chart-expand"
              />
            ) : null}
          </View>
        </View>
      )}
      emptyTitle={search ? t('No employees match the current filters.') : t('No employees configured.')}
      renderItem={(row) => {
        if (row.kind === 'group') {
          const name = row.manager ? t('Reports to {{name}}', { name: row.manager.name }) : t('Top of the organization');
          const open = search.trim().length > 0 || expanded.has(row.key);
          return (
            <Pressable
              style={styles.group}
              accessibilityRole="button"
              accessibilityLabel={`${name} (${row.count})`}
              accessibilityState={{ expanded: open }}
              disabled={search.trim().length > 0}
              onPress={() => toggle(row.key)}
              testID={`org-toggle-${row.manager?.name ?? 'top'}`}
            >
              <Icon name={open ? 'chevron-down' : 'chevron-forward'} size={16} color="textMuted" />
              <AppText variant="subheading" muted testID={`org-group-${row.manager?.name ?? 'top'}`}>{`${name} (${row.count})`}</AppText>
            </Pressable>
          );
        }
        const { employee } = row;
        const notes = (advice.data?.get(employee.id) ?? []).map((entry) => t(ADVICE_KIND_TEXT[entry.kind]));
        return (
          <ResourceRow
            testID={`org-row-${employee.name}`}
            title={employee.name}
            subtitle={[jobTitle(employee), dutyNames(employee.duties, t), reviewed.get(employee.id), row.nextWake && (employee.hasOffice || row.nextWake.dueUtc) ? nextWakeText(t, row.nextWake, formatRelativeTime) : null].filter(Boolean).join(' \u2022 ')}
            badge={employee.status === 'Active' ? null : employeeStatusBadge(t, employee.status)}
            meta={[row.reports > 0 ? t('{count, plural, one {# direct report} other {# direct reports}}', { count: row.reports }) : '', ...notes].filter(Boolean).join(' \u2022 ') || null}
            selected={selection.selected === employee.id}
            onPress={() => selection.open(employee.id)}
          />
        );
      }}
    />
  );
  return (
    <MasterDetail
      list={list}
      detail={selection.selected ? <EmployeeDetailView key={selection.selected} id={selection.selected} embedded onRetired={() => { selection.clear(); void reload(); }} onChanged={() => void reload()} /> : null}
      onBack={selection.clear}
    />
  );
}

const styles = StyleSheet.create({
  intro: { marginHorizontal: spacing.lg, marginVertical: spacing.sm, gap: spacing.xs, alignItems: 'flex-start' },
  group: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs, minHeight: MIN_TOUCH, paddingHorizontal: spacing.lg, paddingTop: spacing.md, paddingBottom: spacing.xs },
});
