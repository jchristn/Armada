import { Alert } from './Alert';
import { useSession } from '../context/SessionContext';

export function BillingDisabled() {
  const { config } = useSession();
  return (
    <Alert tone="info">
      Billing is not enabled on this service yet. There is nothing to pay.
      {config?.SupportEmail && <> Questions go to <a href={`mailto:${config.SupportEmail}`}>{config.SupportEmail}</a>.</>}
    </Alert>
  );
}
