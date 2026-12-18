import { useMemo, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { getOrganizationTree } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import { MasterDetail, useSelection } from '../../components/resource/Hub';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { DUTY_EXPLANATION, dutyNames, employeeStatusBadge } from '../../lib/duties';
import { employeePath } from '../../navigation/hubLinks';
import { useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { EmployeeDetailView } from './EmployeeDetail';
import { orgChartRows, searchOrgChart } from './orgChart';

/**
 * Organization > Org Chart: who reports to whom, as a read-only list grouped by manager. The place of an employee is
 * changed on the employee's own page; a retired employee is not shown, because its reports moved on.
 */
export function OrgChartTab() {
  const { t } = useLocale();
  const selection = useSelection(employeePath);
  const [search, setSearch] = useState('');
  const { data, loading, refreshing, error, reload, refresh } = useLoad(
    async () => orgChartRows((await fetchAllPages((page) => getOrganizationTree(page))).objects),
    [],
    { live: ['employee.'], fallbackError: t('Failed to load the organization.') },
  );
  useReloadOnFocus(reload);
  const rows = useMemo(() => searchOrgChart(data ?? [], search), [data, search]);

  const list = (
    <ResourceList
      testID="org-chart"
      items={rows}
      keyOf={(row) => row.key}
      loading={loading}
      error={error}
      onRetry={() => void reload()}
      refreshing={refreshing}
      onRefresh={() => void refresh()}
      search={{ value: search, onChange: setSearch, placeholder: t('Search employees...') }}
      header={<AppText variant="caption" muted style={styles.intro}>{`${t('Every employee under the manager it reports to. Those at the top answer to a person.')} ${t(DUTY_EXPLANATION)}`}</AppText>}
      emptyTitle={search ? t('No employees match the current filters.') : t('No employees configured.')}
      renderItem={(row) => {
        if (row.kind === 'group') {
          const name = row.manager ? t('Reports to {{name}}', { name: row.manager.name }) : t('Top of the organization');
          return (
            <View style={styles.group}>
              <AppText variant="subheading" muted accessibilityRole="header" testID={`org-group-${row.manager?.name ?? 'top'}`}>{`${name} (${row.count})`}</AppText>
            </View>
          );
        }
        const { employee } = row;
        return (
          <ResourceRow
            testID={`org-row-${employee.name}`}
            title={employee.name}
            subtitle={[employee.title, dutyNames(employee.duties, t)].filter(Boolean).join(' \u2022 ')}
            badge={employee.status === 'Active' ? null : employeeStatusBadge(t, employee.status)}
            meta={row.reports > 0 ? t('{count, plural, one {# direct report} other {# direct reports}}', { count: row.reports }) : null}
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
  intro: { marginHorizontal: spacing.lg, marginVertical: spacing.sm },
  group: { paddingHorizontal: spacing.lg, paddingTop: spacing.lg, paddingBottom: spacing.xs },
});
