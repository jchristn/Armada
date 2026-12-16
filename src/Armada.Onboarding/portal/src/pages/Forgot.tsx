import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { forgotPassword } from '../api/client';
import { Alert } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { errorMessage } from '../lib/format';

export function Forgot() {
  const [email, setEmail] = useState('');
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await forgotPassword(email.trim());
      setSent(true);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="narrow">
      <PageHeader title="Reset your password" />
      {sent ? (
        <>
          <Alert tone="success">If an account uses {email.trim()}, we sent it a link to set a new password.</Alert>
          <p><Link to="/login">Back to sign in</Link></p>
        </>
      ) : (
        <form onSubmit={onSubmit} className="form">
          <div className="form-group">
            <label htmlFor="email">Email</label>
            <input id="email" type="email" required autoComplete="email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          {error && <Alert tone="error">{error}</Alert>}
          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={busy}>Send reset link</button>
            <Link to="/login" className="btn">Cancel</Link>
          </div>
        </form>
      )}
    </div>
  );
}
