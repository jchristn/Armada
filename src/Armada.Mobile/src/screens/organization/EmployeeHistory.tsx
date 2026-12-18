import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { enumerateEmployeeRevisions, getEmployeeRevision, rollbackEmployee } from 'armada-ai-client';
import type { Employee, EmployeeRevision, EmployeeRevisionOrigin } from 'armada-ai-client/types/models';
import type { PrioritySummaryNames } from '@dashboard/lib/employeePriorities';
import { changedLines } from '@dashboard/lib/definitionDiff';
import { definitionChanges } from '@dashboard/lib/employees';
import { ChangedText } from '../../components/resource/ChangedText';
import { Field, FieldCard, TextBlock } from '../../components/resource/DetailParts';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import type { StatusTone } from '../../components/ui/StatusBadge';
import { ErrorState, LoadingState } from '../../components/ui/States';
import { usePagedList } from '../../data/usePagedList';
import { useLocale, type Translate } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { usePeople } from '../../resource/people';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

const ORIGIN_TEXT: Record<EmployeeRevisionOrigin, string> = {
  Person: 'Changed by a person',
  PersonDirected: 'Changed by an agent that a person directed',
  SelfInitiated: 'Changed by an employee',
  Manifest: 'Applied from a file',
  Upgrade: 'Written by an Armada upgrade',
};

const STATE_BADGE: Record<EmployeeRevision['state'], { label: string; tone: StatusTone }> = {
  Draft: { label: 'Draft', tone: 'pending' },
  Trial: { label: 'On trial', tone: 'warning' },
  Active: { label: 'In use', tone: 'success' },
  Superseded: { label: 'Superseded', tone: 'cancelled' },
  RolledBack: { label: 'Rolled back', tone: 'cancelled' },
};

/** Pure: whether a revision can be put back: it was in use before, and is not now. */
export function canRestore(revision: EmployeeRevision): boolean {
  return revision.state === 'Superseded' || revision.state === 'RolledBack';
}

export interface EmployeeHistoryProps {
  employee: Employee;
  /** The rows of a definition, as the Definition tab shows them. */
  definitionFields: (definition: EmployeeRevision['definition']) => React.ReactNode;
  /** Names of the captains and logins that a definition holds by ID. */
  names: PrioritySummaryNames;
  editable: boolean;
  employeeName: (id: string) => string;
  onRestored: () => void;
}

/** The History tab: every revision of the employee's definition, newest first; an earlier one can be put back. */
export function EmployeeHistory({ employee, definitionFields, names, editable, employeeName, onRestored }: EmployeeHistoryProps) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const { confirm, dialog } = useConfirm('employee-history-confirm');
  const people = usePeople();
  const [open, setOpen] = useState<EmployeeRevision | null>(null);
  const revisions = usePagedList<EmployeeRevision>(
    (page) => enumerateEmployeeRevisions(employee.id, { ...page, order: 'CreatedDescending' }),
    (revision) => revision.id,
    [employee.id, employee.currentRevisionId],
    25,
    t('Failed to load the history.'),
  );

  const author = (revision: EmployeeRevision) => {
    const name = revision.authorEmployeeId ? employeeName(revision.authorEmployeeId) : null;
    const person = revision.directedByUserId ? people.get(revision.directedByUserId) ?? revision.directedByUserId : null;
    if (name && person) return t('{{name}}, asked by {{person}}', { name, person });
    if (name && revision.origin === 'SelfInitiated') return t('{{name}}, on its own', { name });
    return name ?? (revision.authorUserId ? people.get(revision.authorUserId) ?? revision.authorUserId : originText(t, revision));
  };

  function restore(revision: EmployeeRevision) {
    confirm({
      title: t('Roll back {{name}} to revision {{number}}', { name: employee.name, number: revision.number }),
      message: t('{{name}} works by this definition again, in a new revision. The revisions after it stay in the history.', { name: employee.name }),
      confirmLabel: t('Roll back'),
      onConfirm: async () => {
        try {
          await rollbackEmployee(employee.id, revision.number);
          pushToast('success', t('Revision {{number}} is in use again.', { number: revision.number }));
          setOpen(null);
          onRestored();
        } catch (err: unknown) {
          pushToast('error', errorText(err, t('The employee could not be rolled back.')));
        }
      },
    });
  }

  if (revisions.loading && revisions.items.length === 0) return <LoadingState label={t('Loading...')} />;
  if (revisions.error && revisions.items.length === 0) {
    return <ErrorState title={t('Something went wrong')} message={revisions.error} retryLabel={t('Retry')} onRetry={() => void revisions.reload()} />;
  }
  return (
    <View testID="employee-history">
      <AppText variant="caption" muted style={styles.intro}>{t('A revision is written when what the employee does changes. Its place in the organization is not part of it.')}</AppText>
      {revisions.items.length === 0 ? <AppText muted style={styles.intro}>{t('No revisions yet.')}</AppText> : null}
      {revisions.items.map((revision) => (
        <ResourceRow
          key={revision.id}
          testID={`employee-revision-${revision.number}`}
          title={t('Revision {{number}}', { number: revision.number })}
          subtitle={revision.reason || originText(t, revision)}
          badge={{ label: t(STATE_BADGE[revision.state].label), tone: STATE_BADGE[revision.state].tone }}
          meta={[revision.reason ? author(revision) : '', formatDateTime(revision.createdUtc)].filter(Boolean).join(' \u2022 ')}
          onPress={() => setOpen(revision)}
        />
      ))}
      {revisions.hasMore ? <Button label={t('Load more')} variant="secondary" busy={revisions.loadingMore} onPress={() => void revisions.loadMore()} testID="employee-history-more" /> : null}
      <BottomSheet open={open !== null} title={open ? t('Revision {{number}}', { number: open.number }) : ''} onClose={() => setOpen(null)} closeLabel={t('Close')} testID="employee-revision-sheet">
        {open ? (
          <>
            <FieldCard>
              <Field label={t('Changed by')} value={author(open)} testID="employee-revision-author" />
              <Field label={t('Reason')} value={open.reason} />
              {open.evidence.length > 0 ? <Field label={t('Evidence')} value={open.evidence.join('\n')} /> : null}
              <Field label={t('Created')} value={formatDateTime(open.createdUtc)} />
            </FieldCard>
            <RevisionChanges employeeId={employee.id} revision={open} names={names} />
            <FieldCard title={t('Definition')}>{definitionFields(open.definition)}</FieldCard>
            {open.definition.description ? <TextBlock title={t('Description')} text={open.definition.description} /> : null}
            {editable && canRestore(open) ? <Button label={t('Roll back')} variant="secondary" icon="refresh-outline" onPress={() => restore(open)} testID="employee-revision-restore" /> : null}
          </>
        ) : null}
      </BottomSheet>
      {dialog}
    </View>
  );
}

/** What a revision changed from the one before it, field by field. */
function RevisionChanges({ employeeId, revision, names }: { employeeId: string; revision: EmployeeRevision; names: PrioritySummaryNames }) {
  const { t } = useLocale();
  const first = revision.number <= 1;
  const before = useLoad(() => getEmployeeRevision(employeeId, revision.number - 1), [employeeId, revision.number], { enabled: !first, fallbackError: t('Failed to load the history.') });
  const changes = before.data ? definitionChanges(before.data.definition, revision.definition, t, names) : [];
  return (
    <FieldCard title={t('What changed')} testID="employee-revision-changes">
      <View style={styles.changes}>
        {first ? <AppText muted>{t('This is the first revision.')}</AppText>
          : before.error ? <AppText color="danger" accessibilityRole="alert">{before.error}</AppText>
            : !before.data ? <AppText muted>{t('Loading...')}</AppText>
              : changes.length === 0 ? <AppText muted>{t('Nothing in the definition differs from the revision before it.')}</AppText>
                : changes.map((change) => <ChangedText key={change.field} label={t(change.field)} lines={changedLines(change.before, change.after)} />)}
      </View>
    </FieldCard>
  );
}

function originText(t: Translate, revision: EmployeeRevision): string {
  return t(ORIGIN_TEXT[revision.origin] ?? revision.origin);
}

const styles = StyleSheet.create({
  intro: { marginBottom: spacing.sm },
  changes: { padding: spacing.md, gap: spacing.sm },
});
