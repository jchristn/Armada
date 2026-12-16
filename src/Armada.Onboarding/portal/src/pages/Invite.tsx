import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { acceptInvitation, lookupInvitation } from '../api/client';
import type { InvitationLookup } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate } from '../lib/format';
import { PASSWORD_RULES, passwordProblem } from '../lib/password';

export function Invite() {
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const { setSession } = useSession();
  const navigate = useNavigate();
  const [invite, setInvite] = useState<InvitationLookup | null>(null);
  const [lookupError, setLookupError] = useState<string | null>(token ? null : 'This link is missing its token.');
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!token) return;
    lookupInvitation(token).then(setInvite).catch((err) => setLookupError(errorMessage(err)));
  }, [token]);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    const problem = passwordProblem(password, confirm);
    if (problem) {
      setError(problem);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const session = await acceptInvitation(token, firstName.trim(), lastName.trim(), password);
      setSession(session);
      navigate('/getting-started', { replace: true });
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  if (lookupError) {
    return (
      <div className="narrow">
        <PageHeader title="Join an account" />
        <Alert tone="error">{lookupError}</Alert>
        <p>The invitation may have expired or been revoked. Ask the person who invited you for a new one.</p>
      </div>
    );
  }
  if (!invite) return <Loading />;

  return (
    <div className="narrow">
      <PageHeader title={`Join ${invite.TenantName}`} subtitle={<>You were invited as <strong>{invite.Email}</strong>. The invitation expires {formatDate(invite.ExpiresUtc)}.</>} />
      <form onSubmit={onSubmit} className="form">
        <div className="form-row">
          <div className="form-group">
            <label htmlFor="firstName">First name</label>
            <input id="firstName" required autoComplete="given-name" value={firstName} onChange={(e) => setFirstName(e.target.value)} />
          </div>
          <div className="form-group">
            <label htmlFor="lastName">Last name</label>
            <input id="lastName" required autoComplete="family-name" value={lastName} onChange={(e) => setLastName(e.target.value)} />
          </div>
        </div>
        <div className="form-group">
          <label htmlFor="password">Password</label>
          <input id="password" type="password" required autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} aria-describedby="password-rules" />
          <p id="password-rules" className="field-hint">{PASSWORD_RULES}</p>
        </div>
        <div className="form-group">
          <label htmlFor="confirm">Confirm password</label>
          <input id="confirm" type="password" required autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} />
        </div>
        {error && <Alert tone="error">{error}</Alert>}
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={busy}>Join</button>
          <Link to="/" className="btn">Not now</Link>
        </div>
      </form>
    </div>
  );
}
