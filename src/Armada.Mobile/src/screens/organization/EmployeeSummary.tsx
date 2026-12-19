import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { createConversation, enumerateEmployeeInbox } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { REACH_TEXT } from '@dashboard/lib/feedback';
import { EmployeeScorecard } from '../../components/insights/EmployeeScorecard';
import { ActionBar, Field, FieldCard } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { useLocale } from '../../i18n/LocaleContext';
import { conversationHref, employeePath } from '../../navigation/hubLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { LeaveMessageSheet } from './LeaveMessageSheet';

/** Pure: how many employees are below this one, its direct reports and theirs, from the employees the viewer may see. */
export function teamSize(employeeId: string, employees: readonly Employee[]): number {
  const below = new Set<string>();
  let level = [employeeId];
  while (level.length > 0) {
    const next = employees.filter((e) => e.parentEmployeeId && level.includes(e.parentEmployeeId) && !below.has(e.id) && e.status !== 'Retired').map((e) => e.id);
    for (const id of next) below.add(id);
    level = next;
  }
  return below.size;
}

/** Who outside Armada can reach an employee, in a sentence (English, translate with t()). It is changed on the dashboard. */
export const EXPOSURE_TEXT: Record<string, string> = {
  None: 'No. Only people and employees in Armada can give it work.',
  Tenant: 'Yes. Agents with a token of this organization can send it tasks, and so can outside agents given access to it.',
  Public: 'Yes. Anybody can read its Agent Card. Only agents with a token of this organization, or given access to it, can send it tasks.',
};

export interface EmployeeSummaryProps {
  employee: Employee;
  /** Everyone the viewer may see, for the hirer and the team. */
  employees: Employee[];
}

/**
 * The phone's summary of an employee, above its Overview: who hired it and when, how large its team is, how much waits for
 * it, who can reach it from outside, and a Talk action that opens a conversation with it (any employee the person can see,
 * AG-3.13), beside Leave A Message, with when it reads each. A remote employee holds no conversation, so its summary says
 * where to send it a task. Its scorecard of the last 30 days follows.
 */
export function EmployeeSummary({ employee, employees }: EmployeeSummaryProps) {
  const { t, formatDate } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const [opening, setOpening] = useState(false);
  const { data: incoming } = useLoad(() => enumerateEmployeeInbox(employee.id, { state: 'Pending', maxResults: 1 }), [employee.id], { live: ['employee.inbox.'], enabled: employee.status !== 'Retired' });
  const [writing, setWriting] = useState(false);
  const nameOf = (id: string) => employees.find((e) => e.id === id)?.name ?? id;
  const direct = employees.filter((e) => e.parentEmployeeId === employee.id && e.status !== 'Retired').length;
  const team = teamSize(employee.id, employees);
  const date = formatDate(employee.createdUtc);
  const hiredBy = employee.isBuiltIn
    ? t('Built into Armada')
    : employee.createdByEmployeeId
      ? t('Hired by {{name}} on {{date}}', { name: nameOf(employee.createdByEmployeeId), date })
      : t('Added by a person on {{date}}', { date });

  const frozen = employee.status !== 'Active';
  const reads = t(frozen ? 'It is frozen, so it takes no message now.' : REACH_TEXT.message);

  async function talk() {
    setOpening(true);
    try {
      const conversation = await createConversation({ employeeId: employee.id, title: t('Talk with {{name}}', { name: employee.name }) });
      router.push(conversationHref(conversation.id) as Href);
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Failed to open a conversation.')));
    } finally {
      setOpening(false);
    }
  }

  return (
    <>
      <FieldCard title={t('Summary')} testID="employee-summary">
        <Field
          label={t('Hired')}
          value={hiredBy}
          onPress={employee.createdByEmployeeId && !employee.isBuiltIn ? () => router.push(employeePath(employee.createdByEmployeeId!) as Href) : undefined}
          testID="employee-summary-hired"
        />
        <Field
          label={t('Team')}
          value={direct === 0 ? t('Nobody reports to this employee.') : `${t('{count, plural, one {# direct report} other {# direct reports}}', { count: direct })}, ${t('{count, plural, one {# employee in its team} other {# employees in its team}}', { count: team })}`}
          testID="employee-summary-team"
        />
        {incoming ? (
          <Field
            label={t('Incoming')}
            value={incoming.totalRecords > 0 ? t('{count, plural, one {# item waits for it} other {# items wait for it}}', { count: incoming.totalRecords }) : t('Nothing waits for it.')}
            testID="employee-summary-incoming"
          />
        ) : null}
        {employee.exposure && employee.status !== 'Retired' ? <Field label={t('Reachable from outside')} value={t(EXPOSURE_TEXT[employee.exposure] ?? employee.exposure)} testID="employee-summary-exposure" /> : null}
        {employee.status !== 'Retired' && employee.runtimeKind === 'Remote' ? <Field label={t('Works')} value={t('An agent outside Armada does its work. Send it a task from the dashboard, the editor or the command line.')} testID="employee-summary-remote" /> : null}
        {employee.status !== 'Retired' && employee.runtimeKind !== 'Remote' ? (
          <ActionBar>
            <Button label={t('Talk')} icon="chatbubbles-outline" style={resourceStyles.action} busy={opening} onPress={() => void talk()} accessibilityHint={t('Open a conversation with {{name}}', { name: employee.name })} testID="employee-talk" />
            <Button label={t('Leave a message')} icon="mail-outline" variant="secondary" style={resourceStyles.action} onPress={() => setWriting(true)} accessibilityHint={reads} disabled={frozen} testID="employee-leave-message" />
          </ActionBar>
        ) : null}
        {employee.status !== 'Retired' && employee.runtimeKind !== 'Remote' ? (
          <View style={styles.when} testID="employee-summary-when">
            <AppText variant="caption" muted>{`${t('Talk')}: ${t(REACH_TEXT.talk)}`}</AppText>
            <AppText variant="caption" muted>{`${t('Leave a message')}: ${reads}`}</AppText>
          </View>
        ) : null}
        {writing ? <LeaveMessageSheet employee={employee} onClose={() => setWriting(false)} /> : null}
      </FieldCard>
      <EmployeeScorecard employeeId={employee.id} />
    </>
  );
}

const styles = StyleSheet.create({
  when: { marginHorizontal: spacing.md, marginBottom: spacing.md, gap: 2 },
});
