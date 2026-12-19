import { useSearchParams } from 'react-router-dom';
import { ConsultsTable, DisputesTable, EscalationsTable, MessageThreadsTable } from '../components/feedback/FeedbackTables';
import FindingsTable from '../components/feedback/FindingsTable';
import PageHeader from '../components/shared/PageHeader';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useLocale } from '../context/LocaleContext';
import { useEmployeeName } from '../lib/useEmployeeNames';

/** Missions > Feedback: what employees tell one another about the work, and where it stands. `employee` keeps to one of them. */
export default function Feedback() {
  const { t } = useLocale();
  const [params, setParams] = useSearchParams();
  const employeeId = params.get('employee');
  const employeeName = useEmployeeName(employeeId);

  function everybody() {
    const next = new URLSearchParams(params);
    next.delete('employee');
    setParams(next, { replace: true });
  }

  const tabs: TabDef[] = [
    { key: 'findings', label: 'Findings', tooltip: 'What reviewers found wrong, what was answered and whether that was accepted.', render: () => <FindingsTable tableKey="feedback-findings" of={employeeId ? { employeeId } : undefined} emptyMessage={t('No findings yet. When a reviewer finds something wrong, it appears here with its answer.')} /> },
    { key: 'disputes', label: 'Disputes', tooltip: 'Findings that two employees do not agree on, and who decided.', render: () => <DisputesTable tableKey="feedback-disputes" employeeId={employeeId} /> },
    { key: 'escalations', label: 'Escalations', tooltip: 'Questions that an employee could not settle and passed up, to a manager or to you.', render: () => <EscalationsTable tableKey="feedback-escalations" employeeId={employeeId} /> },
    { key: 'consults', label: 'Consults', tooltip: 'Single questions from one employee to another, with the answer.', render: () => <ConsultsTable tableKey="feedback-consults" employeeId={employeeId} /> },
    { key: 'messages', label: 'Messages', tooltip: 'Notes between employees and people. Each is read at the next run.', render: () => <MessageThreadsTable tableKey="feedback-messages" employeeId={employeeId} /> },
  ];

  return (
    <div>
      <PageHeader title={t('Feedback')} subtitle={t('What employees tell one another about the work: what reviewers found, what was argued over, and the questions that went up.')} />
      {employeeId && <p className="alert alert-info" role="note">{t('Only: {{name}}', { name: employeeName ?? employeeId })} <button type="button" className="btn btn-sm" onClick={everybody}>{t('Show all')}</button></p>}
      <Tabs param="view" tabs={tabs} ariaLabel="Feedback sections" />
    </div>
  );
}
