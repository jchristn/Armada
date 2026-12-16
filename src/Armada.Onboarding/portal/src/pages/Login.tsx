import { useState, type FormEvent } from 'react';
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom';
import { login, staffLogin, TenantChoiceRequiredError } from '../api/client';
import type { TenantChoice } from '../api/types';
import { Alert } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';
import { safeNext } from '../lib/nav';

/** `/login` and `/staff/login`. A 409 with several tenants shows a tenant picker. */
export function Login({ staff = false }: { staff?: boolean }) {
  const { session, config, setSession } = useSession();
  const [params] = useSearchParams();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [tenants, setTenants] = useState<TenantChoice[] | null>(null);
  const [tenantId, setTenantId] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const fallback = staff ? '/staff/accounts' : '/getting-started';
  const next = safeNext(params.get('next'), fallback);

  if (session?.SignedIn && Boolean(session.IsStaff) === staff) return <Navigate to={next} replace />;

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (tenants && !tenantId) {
      setError('Choose an account.');
      return;
    }
    setBusy(true);
    try {
      const result = staff
        ? await staffLogin(email.trim(), password)
        : await login(email.trim(), password, tenants ? tenantId : null);
      setSession(result);
      navigate(next, { replace: true });
    } catch (err) {
      if (err instanceof TenantChoiceRequiredError) {
        setTenants(err.tenants);
        setTenantId('');
      } else {
        setError(errorMessage(err));
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <PageHeader title={staff ? 'Staff sign in' : 'Sign in'} />
      <form onSubmit={onSubmit} className="form">
        <div className="form-group">
          <label htmlFor="email">Email</label>
          <input id="email" type="email" required autoComplete="username" value={email}
            onChange={(e) => { setEmail(e.target.value); setTenants(null); }} />
        </div>
        <div className="form-group">
          <label htmlFor="password">Password</label>
          <input id="password" type="password" required autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} />
        </div>
        {tenants && (
          <fieldset className="form-group tenant-picker">
            <legend>This email belongs to more than one account. Choose one.</legend>
            {tenants.map((t) => (
              <label key={t.Id} className="radio">
                <input type="radio" name="tenant" value={t.Id} checked={tenantId === t.Id} onChange={() => setTenantId(t.Id)} />
                {t.Name}
              </label>
            ))}
          </fieldset>
        )}
        {error && <Alert tone="error">{error}</Alert>}
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={busy}>{busy ? 'Signing in...' : 'Sign in'}</button>
        </div>
      </form>
      {!staff && (
        <p className="form-links">
          <Link to="/forgot">Forgot your password?</Link>
          {config?.SignupMode !== 'Closed' && <> <span aria-hidden="true">|</span> <Link to="/signup">Create an account</Link></>}
        </p>
      )}
    </div>
  );
}
