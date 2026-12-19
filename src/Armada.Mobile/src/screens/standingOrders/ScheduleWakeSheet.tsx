import { useState } from 'react';
import { scheduleWake } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { intervalText, ONE_TIME_DELAYS, ONE_TIME_NOTE_LENGTH, oneTimeWakeBody, oneTimeWakeForm } from '@dashboard/lib/standingOrders';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { SelectField } from '../../components/ui/SelectSheet';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';

/** Wake an employee once, after a delay, with a note that says what for. Mounted only while open. */
export function ScheduleWakeSheet({ employee, onClose, onScheduled }: { employee: Pick<Employee, 'id' | 'name'>; onClose: () => void; onScheduled: () => void }) {
  const { t, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const [form, setForm] = useState(oneTimeWakeForm);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function save() {
    setBusy(true);
    setError('');
    try {
      const wake = await scheduleWake(oneTimeWakeBody(form, employee.id));
      pushToast('success', t('It wakes {{when}}.', { when: formatRelativeTime(wake.dueUtc) }));
      onScheduled();
    } catch (err: unknown) {
      // The sheet stays open, so the note is not lost.
      setError(errorText(err, t('The wake was not set.')));
      setBusy(false);
    }
  }

  return (
    <BottomSheet
      open
      title={t('Wake {{name}} once', { name: employee.name })}
      onClose={onClose}
      closeLabel={t('Cancel')}
      testID="schedule-wake"
      footer={<Button label={t('Set the wake')} onPress={() => void save()} disabled={!form.note.trim()} busy={busy} testID="schedule-wake-save" />}
    >
      <AppText muted>{t('It wakes one time and looks at what you write. For something it should look after again and again, add a standing order.')}</AppText>
      <TextField label={t('What it should look at or do')} value={form.note} onChangeText={(note) => setForm({ ...form, note })} multiline maxLength={ONE_TIME_NOTE_LENGTH} error={error || null} testID="schedule-wake-note" />
      <SelectField
        label={t('When')}
        value={form.after}
        onChange={(after) => setForm({ ...form, after })}
        closeLabel={t('Close')}
        options={ONE_TIME_DELAYS.map((minutes) => ({ value: String(minutes), label: t('In {{time}}', { time: intervalText(t, minutes) }) }))}
        testID="schedule-wake-when"
      />
    </BottomSheet>
  );
}
