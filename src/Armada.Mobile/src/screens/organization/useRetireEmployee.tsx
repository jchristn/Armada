import { useState, type ReactElement } from 'react';
import { StyleSheet, View } from 'react-native';
import { previewRetire, retireEmployeeWithReason } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { SelectField } from '../../components/ui/SelectSheet';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useEmployees } from '../../resource/employees';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { managerChoices } from './employeeForm';
import { retireParts } from './retirePreview';

/** Retire an employee: what stops with it, who takes its reports, then the confirmation. Mounted only while open. */
function RetireSheet({ employee, onClose, onRetired }: { employee: Employee; onClose: () => void; onRetired: (employee: Employee) => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const employees = useEmployees();
  const [successorId, setSuccessorId] = useState('');
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const preview = useLoad(() => previewRetire(employee.id, { successorId: successorId || null }), [employee.id, successorId], { fallbackError: t('What would stop could not be read.') });
  const refusals = preview.data?.refusals ?? [];

  async function retire() {
    setBusy(true);
    setError('');
    try {
      await retireEmployeeWithReason(employee.id, { successorId: successorId || null, reason: reason.trim() || null });
      pushToast('warning', t('{{name}} is retired.', { name: employee.name }));
      onClose();
      onRetired(employee);
    } catch (err: unknown) {
      setError(errorText(err, t('The employee could not be retired.')));
      setBusy(false);
    }
  }

  return (
    <BottomSheet
      open
      title={t('Retire {{name}}', { name: employee.name })}
      onClose={() => { if (!busy) onClose(); }}
      closeLabel={t('Cancel')}
      testID="employee-retire-sheet"
      footer={(
        <>
          <Button label={t('Retire')} variant="danger" onPress={() => void retire()} disabled={!preview.data || preview.loading || refusals.length > 0} busy={busy} testID="employee-retire-submit" />
          <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={busy} />
        </>
      )}
    >
      <View style={styles.body}>
        {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
        <AppText>{t('{{name}} takes no new work. Its inbox closes, its permissions stop, and every record stays.', { name: employee.name })}</AppText>
        {employee.hasOffice ? <AppText>{t('Its conversations stay and take no more messages.')}</AppText> : null}
        {refusals.length > 0 ? <Banner tone="warning" title={t('It cannot be retired:')} message={refusals.map((refusal) => refusal.message).join('\n')} /> : null}
        <SelectField
          label={t('Who takes over its direct reports')}
          value={successorId}
          onChange={setSuccessorId}
          closeLabel={t('Close')}
          options={[{ value: '', label: t('Its manager') }, ...managerChoices(employees, employee).map((e) => ({ value: e.id, label: e.name }))]}
          testID="employee-retire-successorId"
        />
        <View style={styles.part} testID="employee-retire-preview" accessibilityLiveRegion="polite">
          <AppText variant="label" accessibilityRole="header">{t('What this stops')}</AppText>
          {preview.data ? retireParts(t, preview.data).map((part) => (
            <View key={part.key} style={styles.part}>
              <AppText>{part.text}</AppText>
              {part.rows.map((row, index) => <AppText key={`${row}-${index}`} muted>{`\u2022 ${row}`}</AppText>)}
            </View>
          )) : preview.error ? (
            <>
              <AppText color="danger" accessibilityRole="alert">{preview.error}</AppText>
              <Button label={t('Retry')} variant="secondary" onPress={() => void preview.reload()} />
            </>
          ) : <AppText muted>{t('Loading...')}</AppText>}
        </View>
        <TextField label={t('Reason (optional)')} value={reason} onChangeText={setReason} maxLength={500} testID="employee-retire-reason" />
      </View>
    </BottomSheet>
  );
}

/** The retire sheet of a screen: `retire(employee)` opens it, and `sheet` is rendered once. */
export function useRetireEmployee(onRetired: (employee: Employee) => void): { retire: (employee: Employee) => void; sheet: ReactElement | null } {
  const [employee, setEmployee] = useState<Employee | null>(null);
  return { retire: setEmployee, sheet: employee ? <RetireSheet employee={employee} onClose={() => setEmployee(null)} onRetired={onRetired} /> : null };
}

const styles = StyleSheet.create({ body: { gap: spacing.md }, part: { gap: spacing.xs } });
