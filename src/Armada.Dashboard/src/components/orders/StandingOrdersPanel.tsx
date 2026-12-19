import type { Employee } from 'armada-ai-client/types/models';
import Tabs from '../shared/Tabs';
import TriggerList from '../triggers/TriggerList';
import OrderList from './OrderList';

/** Standing orders and the triggers that start work, of the organization or of one employee. */
export default function StandingOrdersPanel({ employee }: { employee?: Employee }) {
  return (
    <Tabs param="view" ariaLabel="Standing Orders and Triggers" tabs={[
      { key: 'list', label: 'Standing Orders', tooltip: 'Duties that employees keep without being asked.', render: () => <OrderList employee={employee} /> },
      { key: 'triggers', label: 'Triggers', tooltip: 'What starts work when something happens: a webhook, GitHub or an event in Armada.', render: () => <TriggerList employee={employee} /> },
    ]} />
  );
}
