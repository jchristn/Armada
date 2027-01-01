import { Link } from 'react-router-dom';
import type { Employee } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { definitionFields } from '../../lib/employees';
import { usesServerCaptains, type PrioritySummaryNames } from '../../lib/employeePriorities';
import EmployeeToolServers from '../toolServers/EmployeeToolServers';
import DutyBadges from './DutyBadges';
import EmployeeEnvelopes from './EmployeeEnvelopes';
import EmployeePromptCard from './EmployeePromptCard';
import EmployeeSkillsPanel from './EmployeeSkillsPanel';

/** What each field of a definition means, by its English name. */
const FIELD_TIPS: Record<string, string> = {
  'Default Captain': 'Captain tried first for this employee\'s missions when Captain priorities is empty; if it is busy, work falls back by tier. None uses normal routing. Ignored once priorities are set.',
  'Captain priorities': 'Captain classes tried in order (arrow = then) when assigning this employee\'s missions. None means the default captain and normal routing are used.',
  'Tier-up ladder': 'Captain classes, lowest rung first, that a work stage moves up when its captain cannot finish. None means work moves only to a captain with a higher tier.',
  'Selection strategy': 'How this employee picks among matching captains. Server setting follows Settings > Server > Captain selection.',
  'When a priority is unavailable': 'Try lower priorities moves down the list when a priority has no free captain. Wait for the first priority uses only priority 1 and waits for it.',
  'When all priorities are unavailable': 'Wait keeps the mission Pending until a listed captain is free. Use any eligible captain falls back to normal employee and tier routing.',
};

/** The definition that a revision keeps: duties, instructions, skills, routing and stage time. */
export default function EmployeeDefinitionTab({ employee, names, canChange = false }: { employee: Employee; names: PrioritySummaryNames; canChange?: boolean }) {
  const { t } = useLocale();
  // A tool server is a person's to give, and only an administrator's.
  const { isAdmin, isTenantAdmin } = useAuth();
  const canGrant = canChange && (isAdmin || isTenantAdmin);
  return (
    <>
      <p className="text-dim">{t('Each change to these fields is kept as a revision in the History tab.')}</p>
      <div className="detail-grid">
        {definitionFields(employee, t, names).filter((field) => !field.long && field.field !== 'Description').map(({ field, text }) => (
          <div className="detail-field" key={field}>
            <span className="detail-label" title={FIELD_TIPS[field] ? t(FIELD_TIPS[field]) : undefined}>{t(field)}</span>
            {field === 'Duties' ? <DutyBadges duties={employee.duties} />
              : field === 'Prompt Template Name' ? <Link to={`/prompt-templates/${encodeURIComponent(employee.promptTemplateName)}`}>{text}</Link>
                : <span>{text}</span>}
          </div>
        ))}
      </div>
      {usesServerCaptains(employee) && (
        <p className="text-dim" data-testid="employee-server-captains">
          {t('No captain is set here, so the server setting "Captains for conversations and disputes" applies to conversations.')}{' '}
          <Link to="/server?tab=server">{t('Open the server setting')}</Link>
        </p>
      )}
      <EmployeePromptCard templateName={employee.promptTemplateName} />
      <EmployeeEnvelopes employee={employee} names={names} canChange={canChange} />
      <EmployeeSkillsPanel employeeId={employee.id} canChange={canChange} />
      <EmployeeToolServers employee={employee} canChange={canGrant} />
    </>
  );
}
