import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { verifyEmailChange } from '../api/client';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';

/** `/email/verify?token=`: confirms an email change. */
export function EmailVerify() {
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const { session, refresh } = useSession();
  const [state, setState] = useState<'busy' | 'done' | 'error'>(token ? 'busy' : 'error');
  const [error, setError] = useState<string | null>(token ? null : 'This link is missing its token.');
  const started = useRef(false);

  useEffect(() => {
    if (!token || started.current) return;
    started.current = true;
    verifyEmailChange(token)
      .then(async () => {
        setState('done');
        await refresh();
      })
      .catch((err) => {
        setError(errorMessage(err));
        setState('error');
      });
  }, [token, refresh]);

  return (
    <div className="narrow">
      <PageHeader title="Confirm your new email" />
      {state === 'busy' && <Loading />}
      {state === 'done' && (
        <>
          <Alert tone="success">Your email address is changed. Sign in with the new address from now on.</Alert>
          <p><Link to={session?.SignedIn ? '/account' : '/login'}>{session?.SignedIn ? 'Back to your account' : 'Sign in'}</Link></p>
        </>
      )}
      {state === 'error' && (
        <>
          <Alert tone="error">{error}</Alert>
          <p>The link may have expired. Change the email again from your account page.</p>
        </>
      )}
    </div>
  );
}
