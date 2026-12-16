import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { resetPassword } from '../api/client';
import { Alert } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { errorMessage } from '../lib/format';
import { PASSWORD_RULES, passwordProblem } from '../lib/password';

export function Reset() {
  const [params] = useSearchParams();
  const token = params.get('token') ?? '';
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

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
      await resetPassword(token, password);
      setDone(true);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  if (!token) {
    return (
      <div className="narrow">
        <PageHeader title="Set a new password" />
        <Alert tone="error">This link is missing its token. <Link to="/forgot">Ask for a new link</Link>.</Alert>
      </div>
    );
  }

  return (
    <div className="narrow">
      <PageHeader title="Set a new password" />
      {done ? (
        <>
          <Alert tone="success">Your password is changed. Use it in the app, the dashboard and here.</Alert>
          <p><Link to="/login" className="btn btn-primary">Sign in</Link></p>
        </>
      ) : (
        <form onSubmit={onSubmit} className="form">
          <div className="form-group">
            <label htmlFor="password">New password</label>
            <input id="password" type="password" required autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} aria-describedby="password-rules" />
            <p id="password-rules" className="field-hint">{PASSWORD_RULES}</p>
          </div>
          <div className="form-group">
            <label htmlFor="confirm">Confirm new password</label>
            <input id="confirm" type="password" required autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} />
          </div>
          {error && <Alert tone="error">{error}</Alert>}
          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={busy}>Set password</button>
          </div>
        </form>
      )}
    </div>
  );
}
