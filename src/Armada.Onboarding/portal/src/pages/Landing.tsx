import { Link, Navigate } from 'react-router-dom';
import { useSession } from '../context/SessionContext';
import { PageHeader } from '../components/PageHeader';

export function Landing() {
  const { session, config } = useSession();
  if (session?.SignedIn) return <Navigate to={session.IsStaff ? '/staff/accounts' : '/getting-started'} replace />;
  const signupOpen = config?.SignupMode !== 'Closed';
  return (
    <div className="landing">
      <PageHeader title="Armada" />
      <p className="landing-lead">
        Run AI coding agents across your repositories, from your phone, the web dashboard or the terminal. Harbor runs
        the agents on your own computer; the hosted Admiral coordinates them.
      </p>
      <div className="landing-actions">
        {signupOpen && <Link to="/signup" className="btn btn-primary btn-lg">Create an account</Link>}
        <Link to="/login" className="btn btn-lg">Sign in</Link>
      </div>
      <ul className="landing-points">
        <li><strong>One account</strong> for the mobile app, the dashboard and this portal.</li>
        <li><strong>Harbor</strong> for macOS, Windows and Linux. <Link to="/downloads">Download it</Link>.</li>
        <li><strong>Your data</strong> can be exported or deleted at any time.</li>
      </ul>
    </div>
  );
}
