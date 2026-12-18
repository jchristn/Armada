import { useState } from 'react';
import { useLocale } from '../../i18n/LocaleContext';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { TextField } from '../ui/TextField';

/** Deny with an optional reason, which the employee reads. */
export function DenySheet({ open, onDeny, onClose }: { open: boolean; onDeny: (reason: string) => void; onClose: () => void }) {
  const { t } = useLocale();
  const [reason, setReason] = useState('');
  const close = () => { setReason(''); onClose(); };
  return (
    <BottomSheet open={open} title={t('Deny this request?')} onClose={close} closeLabel={t('Cancel')} testID="deny-sheet">
      <TextField
        label={t('Reason (optional)')}
        hint={t('The employee reads this and can try another way.')}
        placeholder={t('For example: use the test script instead.')}
        value={reason}
        onChangeText={setReason}
        multiline
        testID="deny-reason"
      />
      <Button label={t('Deny')} variant="danger" onPress={() => { onDeny(reason.trim()); close(); }} testID="deny-confirm" />
      <Button label={t('Cancel')} variant="ghost" onPress={close} />
    </BottomSheet>
  );
}
