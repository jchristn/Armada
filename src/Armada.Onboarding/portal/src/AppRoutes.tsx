import { Navigate, Route, Routes } from 'react-router-dom';
import { Loading } from './components/Alert';
import { PortalLayout } from './components/PortalLayout';
import { PublicLayout } from './components/PublicLayout';
import { RequireAuth } from './components/RequireAuth';
import { UnauthorizedRedirect } from './components/UnauthorizedRedirect';
import { useSession } from './context/SessionContext';
import { Account } from './pages/Account';
import { BillingDetails } from './pages/BillingDetails';
import { BillingHistory } from './pages/BillingHistory';
import { Credentials } from './pages/Credentials';
import { Data } from './pages/Data';
import { Downloads } from './pages/Downloads';
import { EmailVerify } from './pages/EmailVerify';
import { Forgot } from './pages/Forgot';
import { GettingStarted } from './pages/GettingStarted';
import { Invite } from './pages/Invite';
import { Landing } from './pages/Landing';
import { Login } from './pages/Login';
import { NotFound } from './pages/NotFound';
import { PaymentMethods } from './pages/PaymentMethods';
import { Reset } from './pages/Reset';
import { Signup } from './pages/Signup';
import { SupportCase } from './pages/SupportCase';
import { SupportList } from './pages/SupportList';
import { SupportNew } from './pages/SupportNew';
import { Subscription } from './pages/Subscription';
import { Users } from './pages/Users';
import { Verify } from './pages/Verify';
import { StaffAccount } from './pages/staff/StaffAccount';
import { StaffAccounts } from './pages/staff/StaffAccounts';
import { StaffAudit } from './pages/staff/StaffAudit';
import { StaffCase } from './pages/staff/StaffCase';
import { StaffCodes } from './pages/staff/StaffCodes';
import { StaffSupport } from './pages/staff/StaffSupport';

/** Downloads use the portal layout when signed in and the public layout otherwise. */
function AdaptiveLayout() {
  const { session, loading } = useSession();
  if (loading) return <Loading />;
  return session?.SignedIn ? <PortalLayout /> : <PublicLayout />;
}

export function AppRoutes() {
  return (
    <>
      <UnauthorizedRedirect />
      <Routes>
        <Route element={<PublicLayout />}>
          <Route path="/" element={<Landing />} />
          <Route path="/signup" element={<Signup />} />
          <Route path="/verify" element={<Verify />} />
          <Route path="/login" element={<Login />} />
          <Route path="/forgot" element={<Forgot />} />
          <Route path="/reset" element={<Reset />} />
          <Route path="/invite" element={<Invite />} />
          <Route path="/email/verify" element={<EmailVerify />} />
          <Route path="/staff/login" element={<Login staff />} />
          <Route path="*" element={<NotFound />} />
        </Route>

        <Route element={<AdaptiveLayout />}>
          <Route path="/downloads" element={<Downloads />} />
        </Route>

        <Route element={<RequireAuth />}>
          <Route element={<PortalLayout />}>
            <Route path="/getting-started" element={<GettingStarted />} />
            <Route path="/account" element={<Account />} />
            <Route path="/subscription" element={<Subscription />} />
            <Route path="/support" element={<SupportList />} />
            <Route path="/support/new" element={<SupportNew />} />
            <Route path="/support/:id" element={<SupportCase />} />
            <Route element={<RequireAuth blockWhenRestricted />}>
              <Route path="/credentials" element={<Credentials />} />
            </Route>
            <Route element={<RequireAuth admin />}>
              <Route path="/data" element={<Data />} />
              <Route path="/billing" element={<Navigate to="/billing/payment-methods" replace />} />
              <Route path="/billing/payment-methods" element={<PaymentMethods />} />
              <Route path="/billing/history" element={<BillingHistory />} />
              <Route path="/billing/details" element={<BillingDetails />} />
            </Route>
            <Route element={<RequireAuth admin blockWhenRestricted />}>
              <Route path="/users" element={<Users />} />
            </Route>
          </Route>
        </Route>

        <Route element={<RequireAuth staff />}>
          <Route element={<PortalLayout />}>
            <Route path="/staff" element={<Navigate to="/staff/accounts" replace />} />
            <Route path="/staff/codes" element={<StaffCodes />} />
            <Route path="/staff/accounts" element={<StaffAccounts />} />
            <Route path="/staff/accounts/:id" element={<StaffAccount />} />
            <Route path="/staff/support" element={<StaffSupport />} />
            <Route path="/staff/support/:id" element={<StaffCase />} />
            <Route path="/staff/audit" element={<StaffAudit />} />
          </Route>
        </Route>
      </Routes>
    </>
  );
}
