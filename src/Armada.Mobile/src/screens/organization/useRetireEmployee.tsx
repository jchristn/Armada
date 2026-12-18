import { useState, type ReactElement } from 'react';
import { retireEmployee } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { FormSheet, strOrNull } from '../../components/resource/FormSheet';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useEmployees } from '../../resource/employees';
import { managerChoices } from './employeeForm';

function RetireSheet({ employee, onClose, onRetired }: { employee: Employee; onClose: () => void; onRetired: (employee: Employee) => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const employees = useEmployees();
  return (
    <FormSheet
      testID="employee-retire"
      open
      title={t('Retire {{name}}', { name: employee.name })}
      initial={{ successorId: '' }}
      fields={() => [
        { kind: 'note', key: 'about', label: t('A retired employee takes no more work. Its history stays, and its name cannot be used again. This cannot be undone.') },
        {
          kind: 'select', key: 'successorId', label: t('Who takes over its direct reports'),
          options: [{ value: '', label: t('Its manager') }, ...managerChoices(employees, employee).map((e) => ({ value: e.id, label: e.name }))],
        },
      ]}
      submitLabel={t('Retire')}
      onClose={onClose}
      onSubmit={async (values) => {
        await retireEmployee(employee.id, strOrNull(values, 'successorId'));
        pushToast('warning', t('{{name}} is retired.', { name: employee.name }));
        onClose();
        onRetired(employee);
      }}
    />
  );
}

/** The retire sheet of a screen: `retire(employee)` opens it, and `sheet` is rendered once. */
export function useRetireEmployee(onRetired: (employee: Employee) => void): { retire: (employee: Employee) => void; sheet: ReactElement | null } {
  const [employee, setEmployee] = useState<Employee | null>(null);
  return { retire: setEmployee, sheet: employee ? <RetireSheet employee={employee} onClose={() => setEmployee(null)} onRetired={onRetired} /> : null };
}
