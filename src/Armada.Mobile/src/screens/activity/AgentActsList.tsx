import { useRouter, useLocalSearchParams, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';
import { enumerateAgentActs } from 'armada-ai-client';
import type { AgentAct, AgentActDecision } from 'armada-ai-client/types/models';
import { lineageHref } from '@dashboard/lib/lineages';
import { useNames } from '../../approvals/names';
import { statusTone } from '../../components/ask/statusTone';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { param } from '../../resource/links';
import { usePagedLoad } from './usePagedLoad';

const DECISION_TEXT: Record<AgentActDecision, string> = { Allowed: 'Done without asking', NeedsApproval: 'Had to ask', Refused: 'Refused' };

/** A moment from a link, or null when it is none. */
const moment = (value: string) => (value && !Number.isNaN(Date.parse(value)) ? value : null);

/**
 * Activity > Agent Acts: what employees did, newest first. The figures of a brief open it with their own decision and time
 * (`?decision=Allowed&createdAfter=`), so the person sees the acts that were counted.
 */
export function AgentActsList() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const router = useRouter();
  const params = useLocalSearchParams<Record<string, string>>();
  const after = moment(param(params.createdAfter));
  const before = moment(param(params.createdBefore));
  const asked = param(params.decision);
  const [decision, setDecision] = useState<AgentActDecision | 'all'>(asked in DECISION_TEXT ? asked as AgentActDecision : 'Allowed');
  const acts = usePagedLoad((page) => enumerateAgentActs({ ...page, decision: decision === 'all' ? null : decision, createdAfter: after, createdBefore: before }), [decision, after, before], { fallbackError: t('The acts could not be read.') });
  const names = useNames(acts.items.map((act) => act.employeeId));
  return (
    <ResourceList<AgentAct>
      testID="agent-acts"
      items={acts.items}
      keyOf={(act) => act.id}
      header={(
        <View>
          <AppText muted style={resourceStyles.pad}>{t('What employees did on their own, with the permission that allowed each act. Take a permission back, and they ask you first.')}</AppText>
          {after ? (
            <View style={[resourceStyles.pad, resourceStyles.row]}>
              <AppText testID="agent-acts-since">{t('Since {{date}}', { date: formatDateTime(after) })}</AppText>
              <Button label={t('Show all')} variant="ghost" onPress={() => router.setParams({ createdAfter: undefined, createdBefore: undefined })} style={resourceStyles.action} />
            </View>
          ) : null}
        </View>
      )}
      filters={[{ key: 'decision', label: t('Show'), value: decision, options: [...(Object.keys(DECISION_TEXT) as AgentActDecision[]).map((key) => ({ value: key, label: t(DECISION_TEXT[key]) })), { value: 'all', label: t('All') }], onChange: (value) => setDecision(value as AgentActDecision | 'all') }]}
      renderItem={(act) => (
        <ResourceRow
          title={act.summary || act.tool}
          subtitle={[names[act.employeeId ?? ''] ?? act.employeeId, t(DECISION_TEXT[act.decision] ?? act.decision)].filter(Boolean).join(', ')}
          badge={{ label: t(act.result), tone: statusTone(act.result) }}
          meta={formatRelativeTime(act.createdUtc)}
          onPress={act.lineageId ? () => router.push(lineageHref(act.lineageId!) as Href) : undefined}
          testID={`act-${act.id}`}
        />
      )}
      loading={acts.loading}
      error={acts.error}
      onRetry={() => void acts.reload()}
      refreshing={acts.refreshing}
      onRefresh={() => void acts.refresh()}
      onEndReached={acts.loadMore}
      hasMore={acts.hasMore}
      loadingMore={acts.loadingMore}
      emptyTitle={t('No acts match. When an employee does something without asking, it is listed here.')}
    />
  );
}
