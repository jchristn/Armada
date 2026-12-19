import { useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { checkCode, resendSignup, signup } from '../api/client';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';
import { PASSWORD_RULES, passwordProblem } from '../lib/password';

type CodeState = { status: 'idle' | 'checking' } | { status: 'valid'; planName: string | null } | { status: 'invalid'; message: string };

export function Signup() {
  const { config, loading } = useSession();
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [email, setEmail] = useState('');
  const [tenantName, setTenantName] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [code, setCode] = useState('');
  const [codeState, setCodeState] = useState<CodeState>({ status: 'idle' });
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [sentMessage, setSentMessage] = useState<string | null>(null);
  const [resendState, setResendState] = useState<'idle' | 'busy' | 'sent' | 'failed'>('idle');

  if (loading) return <Loading />;
  if (!config) return <Alert tone="error">The sign-up service is not available right now. Try again later.</Alert>;

  if (config.SignupMode === 'Closed') {
    return (
      <div className="narrow">
        <PageHeader title="Create an account" />
        <Alert tone="info">
          Sign-ups are closed right now.
          {config.SupportEmail && <> To ask for access, write to <a href={`mailto:${config.SupportEmail}`}>{config.SupportEmail}</a>.</>}
        </Alert>
        <p><Link to="/login">Sign in</Link> if you already have an account.</p>
      </div>
    );
  }

  const codeRequired = config.SignupMode === 'CodeRequired';

  async function onCodeBlur() {
    const value = code.trim();
    if (!value) {
      setCodeState({ status: 'idle' });
      return;
    }
    setCodeState({ status: 'checking' });
    try {
      const result = await checkCode(value);
      setCodeState(result.Valid
        ? { status: 'valid', planName: result.PlanName }
        : { status: 'invalid', message: 'That code is not valid or has been used up.' });
    } catch (err) {
      setCodeState({ status: 'invalid', message: errorMessage(err) });
    }
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    const problem = passwordProblem(password, confirm);
    if (problem) {
      setError(problem);
      return;
    }
    if (codeRequired && !code.trim()) {
      setError('Enter your sign-up code.');
      return;
    }
    if (codeRequired && codeState.status === 'invalid') {
      setError(codeState.message);
      return;
    }
    setBusy(true);
    try {
      const result = await signup({
        Email: email.trim(),
        FirstName: firstName.trim(),
        LastName: lastName.trim(),
        Password: password,
        TenantName: tenantName.trim(),
        Code: codeRequired ? code.trim() : null,
      });
      setSentTo(email.trim());
      setSentMessage(result?.Message ?? null);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function onResend() {
    if (!sentTo) return;
    setResendState('busy');
    try {
      await resendSignup(sentTo);
      setResendState('sent');
    } catch {
      setResendState('failed');
    }
  }

  if (sentTo) {
    return (
      <div className="narrow">
        <PageHeader title="Check your email" />
        <p>We sent a link to <strong>{sentTo}</strong>. Open it to finish creating your account.</p>
        {sentMessage && <p className="dim">{sentMessage}</p>}
        <p className="dim">The link expires. If it does not arrive in a few minutes, check your spam folder or send it again.</p>
        <div className="form-actions">
          <button type="button" className="btn" onClick={onResend} disabled={resendState === 'busy'}>Send the link again</button>
        </div>
        {resendState === 'sent' && <Alert tone="success">We sent another link.</Alert>}
        {resendState === 'failed' && <Alert tone="error">The link could not be sent. Try again in a minute.</Alert>}
      </div>
    );
  }

  return (
    <div className="narrow">
      <PageHeader title="Create an account" subtitle={<>Already have one? <Link to="/login">Sign in</Link></>} />
      <form onSubmit={onSubmit} className="form" noValidate={false}>
        {codeRequired && (
          <div className="form-group">
            <label htmlFor="code">Sign-up code</label>
            <input
              id="code"
              name="code"
              required
              autoComplete="off"
              value={code}
              onChange={(e) => { setCode(e.target.value); setCodeState({ status: 'idle' }); }}
              onBlur={onCodeBlur}
              aria-describedby="code-status"
              aria-invalid={codeState.status === 'invalid'}
            />
            <p id="code-status" className="field-hint" aria-live="polite">
              {codeState.status === 'checking' && 'Checking the code...'}
              {codeState.status === 'valid' && <span className="text-good">Code accepted{codeState.planName ? `: ${codeState.planName} plan` : ''}.</span>}
              {codeState.status === 'invalid' && <span className="text-bad">{codeState.message}</span>}
              {codeState.status === 'idle' && <>Sign-ups need a code from Armada right now.{config.SupportEmail && <> To ask for one, write to <a href={`mailto:${config.SupportEmail}`}>{config.SupportEmail}</a>.</>}</>}
            </p>
          </div>
        )}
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
          <label htmlFor="email">Email</label>
          <input id="email" type="email" required autoComplete="email" value={email} onChange={(e) => setEmail(e.target.value)} />
        </div>
        <div className="form-group">
          <label htmlFor="tenantName">Team or company name</label>
          <input id="tenantName" required autoComplete="organization" value={tenantName} onChange={(e) => setTenantName(e.target.value)} aria-describedby="tenant-hint" />
          <p id="tenant-hint" className="field-hint">The name of your Armada account. You can invite others to it later.</p>
        </div>
        <div className="form-group">
          <label htmlFor="password">Password</label>
          <input id="password" type="password" required minLength={8} autoComplete="new-password" value={password} onChange={(e) => setPassword(e.target.value)} aria-describedby="password-rules" />
          <p id="password-rules" className="field-hint">{PASSWORD_RULES}</p>
        </div>
        <div className="form-group">
          <label htmlFor="confirm">Confirm password</label>
          <input id="confirm" type="password" required autoComplete="new-password" value={confirm} onChange={(e) => setConfirm(e.target.value)} />
        </div>
        {error && <Alert tone="error">{error}</Alert>}
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={busy}>{busy ? 'Creating...' : 'Create account'}</button>
        </div>
      </form>
    </div>
  );
}
