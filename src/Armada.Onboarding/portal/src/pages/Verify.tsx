import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { verifySignup } from '../api/client';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';

/** `/verify?token=`: finishes sign-up and opens Getting started. */
export function Verify() {
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const { session, setSession } = useSession();
  const navigate = useNavigate();
  const [error, setError] = useState<string | null>(token ? null : 'This link is missing its token.');
  const started = useRef(false);

  useEffect(() => {
    if (!token || started.current) return;
    started.current = true;
    verifySignup(token)
      .then((session) => {
        setSession(session);
        navigate('/getting-started', { replace: true });
      })
      .catch((err) => setError(errorMessage(err)));
  }, [token, setSession, navigate]);

  return (
    <div className="narrow">
      <PageHeader title="Confirming your email" />
      {error ? (
        <>
          <Alert tone="error">{error}</Alert>
          {session?.SignedIn
            ? <p>You are signed in, so your account is ready. <Link to="/getting-started">Go to Getting started</Link>.</p>
            : <p>If you opened it before, your account is ready: <Link to="/login">sign in</Link>. If it expired, <Link to="/signup">sign up again</Link>.</p>}
        </>
      ) : (
        <Loading label="Setting up your account. This can take a few seconds" />
      )}
    </div>
  );
}
