import { useLocalSearchParams } from 'expo-router';
import { employeePath } from '@/navigation/hubLinks';
import { ListDetailRoute } from '@/navigation/listDetail';
import { EmployeeDetailRoute } from '@/screens/organization/EmployeeDetail';
import { OrganizationHub } from '@/screens/organization/OrganizationHub';

/**
 * /employees/:id: one employee. Opened on a window wide enough for list and detail, it shows the Organization hub's
 * Employees list with this employee selected beside it (deep links and notifications land with the list on the left);
 * narrower windows show the employee alone.
 */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  const key = String(params.id ?? '');
  return (
    <ListDetailRoute path={employeePath(key)} id={key} tab="employees" list={<OrganizationHub />} detail={<EmployeeDetailRoute />} />
  );
}
