import { useState } from 'react';
import { enumerateLineages } from 'armada-ai-client';
import type { Lineage, LineageState } from 'armada-ai-client/types/models';
import { lineageTitle, ROOT_KIND_TEXT } from '@dashboard/lib/lineages';
import { useNames } from '../../approvals/names';
import { statusTone } from '../../components/ask/statusTone';
import { ResourceList } from '../../components/resource/ResourceList';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { useLocale } from '../../i18n/LocaleContext';
import { usePeople } from '../../resource/people';
import { usePagedLoad } from '../activity/usePagedLoad';

/** Activity > Lineages: each piece of work with everything it caused. */
export function LineagesList({ selectedId, onOpen }: { selectedId?: string | null; onOpen: (id: string) => void }) {
  const { t, formatRelativeTime } = useLocale();
  const people = usePeople();
  const [state, setState] = useState<LineageState | 'all'>('all');
  const lineages = usePagedLoad((page) => enumerateLineages({ ...page, status: state === 'all' ? null : state }), [state], { live: ['lineage.', 'freeze.'], fallbackError: t('The lineages could not be read.') });
  const names = useNames(lineages.items.map((lineage) => lineage.rootEmployeeId));
  return (
    <ResourceList<Lineage>
      testID="lineages"
      items={lineages.items}
      keyOf={(lineage) => lineage.id}
      header={<AppText muted style={resourceStyles.pad}>{t('A lineage is one piece of work with everything it caused, so you can follow it from the first request to the last mission.')}</AppText>}
      filters={[{ key: 'state', label: t('Show'), value: state, options: [{ value: 'all', label: t('All') }, { value: 'Open', label: t('Open') }, { value: 'Frozen', label: t('Frozen') }, { value: 'Closed', label: t('Closed') }], onChange: (value) => setState(value as LineageState | 'all') }]}
      renderItem={(lineage) => (
        <ResourceRow
          title={lineageTitle(lineage, t)}
          subtitle={[[lineage.title ? t(ROOT_KIND_TEXT[lineage.rootKind] ?? lineage.rootKind) : '', lineage.people.map((person) => people.get(person.userId) ?? person.userId).join(', ')].filter(Boolean).join(': '), names[lineage.rootEmployeeId ?? ''], [t('{count, plural, one {# mission} other {# missions}}', { count: lineage.missionCount }), t('{count, plural, one {# answer} other {# answers}}', { count: lineage.turnCount })].join(', ')].filter(Boolean).join('. ')}
          badge={{ label: t(lineage.state), tone: statusTone(lineage.state) }}
          meta={formatRelativeTime(lineage.lastActivityUtc)}
          selected={lineage.id === selectedId}
          onPress={() => onOpen(lineage.id)}
          testID={`lineage-${lineage.id}`}
        />
      )}
      loading={lineages.loading}
      error={lineages.error}
      onRetry={() => void lineages.reload()}
      refreshing={lineages.refreshing}
      onRefresh={() => void lineages.refresh()}
      onEndReached={lineages.loadMore}
      hasMore={lineages.hasMore}
      loadingMore={lineages.loadingMore}
      emptyTitle={t('No lineages match. Every piece of work that an employee starts appears here.')}
    />
  );
}
