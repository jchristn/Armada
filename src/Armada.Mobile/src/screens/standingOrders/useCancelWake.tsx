import type { ReactElement } from 'react';
import { cancelWake } from 'armada-ai-client';
import type { Wake } from 'armada-ai-client/types/models';
import { useConfirm } from '../../components/resource/ResourceRow';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';

/** Cancel a one-time wake that still waits, after a confirmation. */
export function useCancelWake(onChanged: () => void): { cancel: (wake: Wake) => void; dialog: ReactElement } {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const { confirm, dialog } = useConfirm('wake-confirm');
  return {
    dialog,
    cancel: (wake) => confirm({
      title: t('Cancel this wake?'),
      message: t('The employee does not wake for it. You can set a new one at any time.'),
      confirmLabel: t('Cancel the wake'),
      cancelLabel: t('Keep it'),
      onConfirm: async () => {
        try {
          await cancelWake(wake.id);
          pushToast('success', t('The wake is cancelled.'));
        } catch (err: unknown) {
          pushToast('error', errorText(err, t('The wake could not be cancelled.')));
        }
        onChanged();
      },
    }),
  };
}
