import { useRouter, type Href } from 'expo-router';
import { listEmployeeMemory } from 'armada-ai-client';
import type { Employee, Memory, MemoryScope } from 'armada-ai-client/types/models';
import { lineageHref } from '@dashboard/lib/lineages';
import { useNames } from '../../approvals/names';
import { FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { usePeople } from '../../resource/people';
import { usePagedLoad } from '../activity/usePagedLoad';

/** Whose note it is (English, translate with t()). */
export const NOTE_SCOPE_TEXT: Record<MemoryScope, string> = { Employee: 'Its own note', Team: 'A note of its team', Organization: 'A note of the whole organization', Tenant: 'A shared memory' };

/**
 * The notes an employee reads in every turn, and where each came from: whose note it is, who wrote it and when, and the work
 * it was written in. A note that came from outside content says so. Notes are changed on the dashboard.
 */
export function PinnedNotes({ employee }: { employee: Employee }) {
  const { t, formatDate } = useLocale();
  const router = useRouter();
  const people = usePeople();
  const notes = usePagedLoad((page) => listEmployeeMemory(employee.id, { ...page, reads: true, pinned: true, maxResults: 25 }), [employee.id], { fallbackError: t('The notes could not be read.') });
  const names = useNames(notes.items.map((note) => note.writtenByEmployeeId));

  function origin(note: Memory): string {
    const who = note.writtenByUserId ? people.get(note.writtenByUserId) ?? t('a person') : note.writtenByEmployeeId ? names[note.writtenByEmployeeId] ?? note.writtenByEmployeeId : 'Armada';
    return [t(NOTE_SCOPE_TEXT[note.memoryScope ?? 'Tenant']), t('written by {{name}} on {{date}}', { name: who, date: formatDate(note.lastUpdateUtc) })].join(', ');
  }

  return (
    <FieldCard title={t('Notes it always reads')} testID="employee-notes">
      {notes.loading ? <AppText muted style={resourceStyles.pad}>{t('Loading...')}</AppText> : null}
      {notes.error ? <AppText color="danger" accessibilityRole="alert" style={resourceStyles.pad}>{notes.error}</AppText> : null}
      {!notes.loading && !notes.error && notes.items.length === 0 ? <AppText muted style={resourceStyles.pad}>{t('No pinned notes. What it remembers is found by search when it needs it.')}</AppText> : null}
      {notes.items.map((note) => (
        <ResourceRow
          key={note.id}
          title={note.summary || note.content}
          subtitle={origin(note)}
          badge={note.fromUntrusted ? { label: t('From outside content'), tone: 'warning' } : null}
          onPress={note.lineageId ? () => router.push(lineageHref(note.lineageId!) as Href) : undefined}
          testID={`note-${note.id}`}
        />
      ))}
      {notes.hasMore ? <Button label={t('Load more')} variant="ghost" onPress={notes.loadMore} busy={notes.loadingMore} /> : null}
    </FieldCard>
  );
}
