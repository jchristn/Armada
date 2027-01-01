import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import type { Employee } from 'armada-ai-client/types/models';
import { usesServerCaptains } from '../../lib/employeePriorities';
import EmployeeDefinitionTab from './EmployeeDefinitionTab';

vi.mock('../../context/AuthContext', () => ({ useAuth: () => ({ isAdmin: true, isTenantAdmin: false }) }));
vi.mock('../../context/LocaleContext', () => ({ useLocale: () => ({ t: (text: string) => text }) }));
vi.mock('../toolServers/EmployeeToolServers', () => ({ default: () => null }));
vi.mock('./EmployeeEnvelopes', () => ({ default: () => null }));
vi.mock('./EmployeePromptCard', () => ({ default: () => null }));
vi.mock('./EmployeeSkillsPanel', () => ({ default: () => null }));

const EXECUTIVE = {
  id: 'emp_1', name: 'Product', promptTemplateName: 'employee.executive', duties: ['Converse'], hasOffice: true,
  captainPriorities: [], ladder: [], defaultCaptainId: null, selectionStrategy: null, priorityAvailability: 'FallThrough', priorityExhaustion: 'Wait',
} as unknown as Employee;

describe('EmployeeDefinitionTab', () => {
  it('says that the server setting applies to an executive without captains, and links to it', () => {
    render(<MemoryRouter><EmployeeDefinitionTab employee={EXECUTIVE} names={{}} /></MemoryRouter>);
    expect(screen.getByTestId('employee-server-captains')).toHaveTextContent('the server setting "Captains for conversations and disputes" applies to conversations');
    expect(screen.getByRole('link', { name: 'Open the server setting' })).toHaveAttribute('href', '/server?tab=server');
  });

  it('says nothing for an employee with captains of its own or one that only does missions', () => {
    for (const over of [{ captainPriorities: [{ runtime: 'Codex' }] }, { defaultCaptainId: 'cpt_1' }, { hasOffice: false, duties: ['Build'] }]) {
      expect(usesServerCaptains({ ...EXECUTIVE, ...over } as Employee)).toBe(false);
    }
    expect(usesServerCaptains({ ...EXECUTIVE, hasOffice: false, duties: ['Manage'] } as Employee)).toBe(true);
    render(<MemoryRouter><EmployeeDefinitionTab employee={{ ...EXECUTIVE, defaultCaptainId: 'cpt_1' }} names={{}} /></MemoryRouter>);
    expect(screen.queryByTestId('employee-server-captains')).not.toBeInTheDocument();
  });
});
