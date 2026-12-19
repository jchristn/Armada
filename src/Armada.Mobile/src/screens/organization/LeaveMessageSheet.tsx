import { useState } from 'react';
import { sendMessage } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { AppText } from '../../components/ui/AppText';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';

/** Write to an employee without waiting for it: it reads the message at its next run. Mounted only while open. */
export function LeaveMessageSheet({ employee, onClose }: { employee: Pick<Employee, 'id' | 'name'>; onClose: () => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [subject, setSubject] = useState('');
  const [body, setBody] = useState('');
  const [sending, setSending] = useState(false);
  const [error, setError] = useState('');

  async function send() {
    setSending(true);
    setError('');
    try {
      await sendMessage({ to: [employee.id], subject: subject.trim() || null, body: body.trim() });
      pushToast('success', t('{{name}} reads your message at its next run.', { name: employee.name }));
      onClose();
    } catch (err: unknown) {
      // The sheet stays open, so nothing that was written is lost.
      setError(errorText(err, t('The message was not sent.')));
      setSending(false);
    }
  }

  return (
    <BottomSheet
      open
      title={t('Leave a message for {{name}}', { name: employee.name })}
      onClose={onClose}
      closeLabel={t('Cancel')}
      testID="leave-message"
      footer={<Button label={t('Send')} onPress={() => void send()} disabled={!body.trim()} busy={sending} testID="leave-message-send" />}
    >
      <AppText muted>{t('It reads this at its next run. To get an answer while you wait, talk with it instead.')}</AppText>
      <TextField label={t('Subject (optional)')} value={subject} onChangeText={setSubject} maxLength={200} testID="leave-message-subject" />
      <TextField label={t('Message')} value={body} onChangeText={setBody} multiline maxLength={16000} error={error || null} testID="leave-message-body" />
    </BottomSheet>
  );
}
