import type { ReactElement } from 'react';
import { restoreEmployee } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { useConfirm } from '../../components/resource/ResourceRow';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';

/** Bring a retired employee back: `restore(employee)` says what comes back and what does not, then asks; `dialog` is rendered once. */
export function useRestoreEmployee(onRestored: (employee: Employee) => void): { restore: (employee: Employee) => void; dialog: ReactElement } {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const { confirm, dialog } = useConfirm('employee-restore-confirm');
  const restore = (employee: Employee) => confirm({
    title: t('Bring {{name}} back?', { name: employee.name }),
    message: t('It takes work again with the definition it had, under its old manager if that one still works here. Permissions that stopped stay stopped, and the employees that moved stay where they are.'),
    confirmLabel: t('Bring back'),
    onConfirm: async () => {
      try {
        const result = await restoreEmployee(employee.id);
        pushToast('success', t('{{name}} is back.', { name: employee.name }));
        onRestored(result.employee ?? employee);
      } catch (err: unknown) {
        pushToast('error', errorText(err, t('The employee could not be brought back.')));
      }
    },
  });
  return { restore, dialog };
}
