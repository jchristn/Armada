import type { Employee } from 'armada-ai-client/types/models';
import Tabs from '../shared/Tabs';
import TriggerList from '../triggers/TriggerList';
import OneTimeWakeList from './OneTimeWakeList';
import OrderList from './OrderList';

/** Standing orders and the triggers that start work, of the organization or of one employee. */
export default function StandingOrdersPanel({ employee }: { employee?: Employee }) {
  return (
    <Tabs param="view" ariaLabel="Standing Orders and Triggers" tabs={[
      { key: 'list', label: 'Orders', tooltip: 'Duties that employees keep without being asked.', render: () => <OrderList employee={employee} /> },
      { key: 'once', label: 'One-time wakes', tooltip: 'Wakes set for one time, by you or by the employee itself.', render: () => <OneTimeWakeList employee={employee} /> },
      { key: 'triggers', label: 'Triggers', tooltip: 'What starts work when something happens, so that nobody has to look for it.', render: () => <TriggerList employee={employee} /> },
    ]} />
  );
}
