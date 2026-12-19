import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { changeEmail, changePassword, logoutAll, updateProfile } from '../api/client';
import { Alert } from '../components/Alert';
import { CopyField } from '../components/CopyButton';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { a2aUrl } from '../lib/admiral';
import { errorMessage } from '../lib/format';
import { PASSWORD_RULES, passwordProblem } from '../lib/password';

type Result = { tone: 'success' | 'error'; text: string } | null;

export function Account() {
  const { session, config, setSession, clearSession } = useSession();
  const navigate = useNavigate();
  const restricted = Boolean(session?.Restricted);
  const agentsUrl = a2aUrl(session?.AdmiralUrl || config?.DefaultAdmiralUrl, session?.TenantId);

  const [firstName, setFirstName] = useState(session?.FirstName ?? '');
  const [lastName, setLastName] = useState(session?.LastName ?? '');
  const [profileResult, setProfileResult] = useState<Result>(null);

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [passwordResult, setPasswordResult] = useState<Result>(null);

  const [newEmail, setNewEmail] = useState('');
  const [emailPassword, setEmailPassword] = useState('');
  const [emailResult, setEmailResult] = useState<Result>(null);

  const [confirmLogoutAll, setConfirmLogoutAll] = useState(false);
  const [busy, setBusy] = useState<string | null>(null);

  useEffect(() => {
    setFirstName(session?.FirstName ?? '');
    setLastName(session?.LastName ?? '');
  }, [session?.FirstName, session?.LastName]);

  async function onProfile(e: FormEvent) {
    e.preventDefault();
    setBusy('profile');
    try {
      setSession(await updateProfile(firstName.trim(), lastName.trim()));
      setProfileResult({ tone: 'success', text: 'Saved.' });
    } catch (err) {
      setProfileResult({ tone: 'error', text: errorMessage(err) });
    } finally {
      setBusy(null);
    }
  }

  async function onPassword(e: FormEvent) {
    e.preventDefault();
    const problem = passwordProblem(newPassword, confirmPassword);
    if (problem) {
      setPasswordResult({ tone: 'error', text: problem });
      return;
    }
    setBusy('password');
    try {
      await changePassword(currentPassword, newPassword);
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      setPasswordResult({ tone: 'success', text: 'Password changed. Use the new one in the app and the dashboard too.' });
    } catch (err) {
      setPasswordResult({ tone: 'error', text: errorMessage(err) });
    } finally {
      setBusy(null);
    }
  }

  async function onEmail(e: FormEvent) {
    e.preventDefault();
    setBusy('email');
    try {
      await changeEmail(newEmail.trim(), emailPassword);
      setEmailPassword('');
      setEmailResult({ tone: 'success', text: `We sent a link to ${newEmail.trim()}. Your email changes when you open it.` });
    } catch (err) {
      setEmailResult({ tone: 'error', text: errorMessage(err) });
    } finally {
      setBusy(null);
    }
  }

  async function onLogoutAll() {
    setBusy('logout');
    try {
      await logoutAll();
      clearSession();
      navigate('/login', { replace: true });
    } catch (err) {
      setConfirmLogoutAll(false);
      setProfileResult({ tone: 'error', text: errorMessage(err) });
    } finally {
      setBusy(null);
    }
  }

  return (
    <div className="stack">
      <PageHeader title="Account" />
      {restricted && <Alert tone="warning">Account changes are not available while the account is suspended or scheduled for deletion.</Alert>}

      <section className="card" aria-labelledby="acct-profile">
        <h2 id="acct-profile">Profile</h2>
        <dl className="details">
          <dt>Email</dt><dd>{session?.Email}</dd>
          <dt>Account</dt><dd>{session?.TenantName}{session?.IsTenantAdmin ? ' (tenant admin)' : ''}</dd>
          <dt>Plan</dt><dd>{session?.PlanName ?? 'None'}</dd>
        </dl>
        {!restricted && (
          <form onSubmit={onProfile} className="form">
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
            {profileResult && <Alert tone={profileResult.tone}>{profileResult.text}</Alert>}
            <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy !== null}>Save name</button></div>
          </form>
        )}
      </section>

      {agentsUrl && (
        <section className="card" aria-labelledby="acct-a2a">
          <h2 id="acct-a2a">Address for other agents</h2>
          <p>
            Agents that speak A2A reach your employees at this address, followed by the employee&apos;s handle. Nobody is reachable
            until you expose an employee on its page in the dashboard.
          </p>
          <CopyField id="a2aUrl" label="A2A address" value={agentsUrl} />
        </section>
      )}

      {!restricted && (
        <>
          <section className="card" aria-labelledby="acct-password">
            <h2 id="acct-password">Password</h2>
            <form onSubmit={onPassword} className="form">
              <div className="form-group">
                <label htmlFor="currentPassword">Current password</label>
                <input id="currentPassword" type="password" required autoComplete="current-password" value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} />
              </div>
              <div className="form-group">
                <label htmlFor="newPassword">New password</label>
                <input id="newPassword" type="password" required autoComplete="new-password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} aria-describedby="pw-rules" />
                <p id="pw-rules" className="field-hint">{PASSWORD_RULES}</p>
              </div>
              <div className="form-group">
                <label htmlFor="confirmPassword">Confirm new password</label>
                <input id="confirmPassword" type="password" required autoComplete="new-password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} />
              </div>
              {passwordResult && <Alert tone={passwordResult.tone}>{passwordResult.text}</Alert>}
              <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy !== null}>Change password</button></div>
            </form>
          </section>

          <section className="card" aria-labelledby="acct-email">
            <h2 id="acct-email">Email address</h2>
            <form onSubmit={onEmail} className="form">
              <div className="form-group">
                <label htmlFor="newEmail">New email</label>
                <input id="newEmail" type="email" required autoComplete="email" value={newEmail} onChange={(e) => setNewEmail(e.target.value)} />
              </div>
              <div className="form-group">
                <label htmlFor="emailPassword">Password</label>
                <input id="emailPassword" type="password" required autoComplete="current-password" value={emailPassword} onChange={(e) => setEmailPassword(e.target.value)} />
              </div>
              {emailResult && <Alert tone={emailResult.tone}>{emailResult.text}</Alert>}
              <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy !== null}>Send confirmation link</button></div>
            </form>
          </section>

          <section className="card" aria-labelledby="acct-sessions">
            <h2 id="acct-sessions">Sessions</h2>
            <p>Sign out of the portal on every browser and device, including this one.</p>
            <div className="form-actions">
              <button type="button" className="btn" onClick={() => setConfirmLogoutAll(true)}>Sign out everywhere</button>
            </div>
          </section>
        </>
      )}

      {confirmLogoutAll && (
        <ConfirmDialog title="Sign out everywhere?" confirmLabel="Sign out everywhere" busy={busy === 'logout'}
          onConfirm={onLogoutAll} onCancel={() => setConfirmLogoutAll(false)}>
          <p>Every portal session ends. The app and dashboard keep their own sign-in.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
