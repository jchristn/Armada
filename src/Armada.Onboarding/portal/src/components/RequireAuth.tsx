import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useSession } from '../context/SessionContext';
import { Alert, Loading } from './Alert';

interface RequireAuthProps {
  /** Staff-only pages. */
  staff?: boolean;
  /** Tenant-admin-only pages. */
  admin?: boolean;
  /** Pages the service refuses while the session is restricted. */
  blockWhenRestricted?: boolean;
}

/** Guards a group of routes: signs the person in first, keeping the page they wanted. */
export function RequireAuth({ staff, admin, blockWhenRestricted }: RequireAuthProps) {
  const { session, loading } = useSession();
  const location = useLocation();

  if (loading) return <Loading />;

  if (!session?.SignedIn) {
    const next = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`${staff ? '/staff/login' : '/login'}?next=${next}`} replace />;
  }

  if (staff && !session.IsStaff) {
    return <Alert tone="error">This page is for Armada staff.</Alert>;
  }
  if (!staff && session.IsStaff) {
    return <Navigate to="/staff/accounts" replace />;
  }
  if (admin && !session.IsTenantAdmin) {
    return <Alert tone="error">This page is for tenant admins. Ask a tenant admin of {session.TenantName ?? 'your account'} for help.</Alert>;
  }
  if (blockWhenRestricted && session.Restricted) {
    // The banner above says that the account is active again and offers the new sign-in.
    if (session.AccountState === 'Active') return <Alert tone="warning">Sign in again to open this page.</Alert>;
    return <Alert tone="warning">This page is not available while the account is suspended or scheduled for deletion.</Alert>;
  }
  return <Outlet />;
}
