import { useState } from 'react';
import { createEmployee, listCaptains, listPromptTemplates, updateEmployee } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, Employee } from 'armada-ai-client/types/models';
import { employeeRoutingForm, type EmployeeRoutingForm } from '@dashboard/lib/employeePriorities';
import { FormSheet, str } from '../../components/resource/FormSheet';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useEmployees } from '../../resource/employees';
import { useReference } from '../../resource/lookups';
import { scopeField, scopeValue, useViewer } from '../configuration/common';
import { employeeFields, employeeFormError, employeePayload, employeeValues, managerChoices } from './employeeForm';
import { EmployeePrioritySheet } from './EmployeePrioritySheet';

export interface EmployeeFormSheetProps {
  /** The employee to change, or null to create one. */
  employee: Employee | null;
  onClose: () => void;
  onSaved: (employee: Employee) => void | Promise<void>;
}

/**
 * Create or edit an employee: who it is, whom it reports to, its duties, its prompt, and which captains it runs on.
 * Saving a change to what it does writes a new revision, with the reason given here. Mounted only while open.
 */
export function EmployeeFormSheet({ employee, onClose, onSaved }: EmployeeFormSheetProps) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const viewer = useViewer();
  const employees = useEmployees();
  const captains = useReference<Captain>(() => listAll(listCaptains));
  const templateNames = useReference(() => listAll(listPromptTemplates)).map((x) => x.name);
  const [routing, setRouting] = useState<EmployeeRoutingForm>(() => employeeRoutingForm(employee ?? undefined));
  const [touched, setTouched] = useState(false);
  const [list, setList] = useState<'captainPriorities' | 'ladder' | null>(null);
  const [initial] = useState(() => ({ ...employeeValues(employee), scope: employee?.scope ?? scopeValue(viewer, {}) }));

  return (
    <>
      <FormSheet
        testID="employee-form"
        open
        title={employee ? t('Edit Employee') : t('Create Employee')}
        initial={initial}
        fields={() => [
          ...employeeFields(t, templateNames, managerChoices(employees, employee), employee),
          scopeField(t, viewer),
          {
            kind: 'select', key: 'defaultCaptainId', label: t('Default Captain'), hint: t('Used only when captain priorities is empty.'),
            options: [{ value: '', label: t('None (default routing)') }, ...captains.map((c) => ({ value: c.id, label: c.name }))],
          },
          { kind: 'action', key: 'priorities', label: t('Captain priorities'), apply: (values) => { setList('captainPriorities'); return values; } },
          { kind: 'action', key: 'ladder', label: t('Tier-up ladder'), apply: (values) => { setList('ladder'); return values; } },
          ...(employee ? [{ kind: 'text' as const, key: 'reason', label: t('Reason for the change'), hint: t('Kept with the revision this change writes.') }] : []),
        ]}
        validate={(values) => employeeFormError(t, values)}
        submitLabel={t('Save')}
        onClose={onClose}
        onSubmit={async (values) => {
          const payload = { ...employeePayload(values, employee), scope: scopeValue(viewer, values, employee?.scope), ...(touched ? routing : {}) };
          const saved = employee ? await updateEmployee(employee.id, payload) : await createEmployee({ ...payload, name: str(values, 'name').trim(), priorityAvailability: routing.priorityAvailability, priorityExhaustion: routing.priorityExhaustion });
          pushToast('success', employee ? t('Employee "{{name}}" saved.', { name: saved.name }) : t('Employee "{{name}}" created.', { name: saved.name }));
          onClose();
          await onSaved(saved);
        }}
      />
      {list ? (
        <EmployeePrioritySheet employee={{ ...routing, name: employee?.name }} list={list} onClose={() => setList(null)} onSave={async (value) => { setRouting(value); setTouched(true); }} />
      ) : null}
    </>
  );
}
