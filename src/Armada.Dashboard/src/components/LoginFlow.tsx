import { useState, type FormEvent } from 'react';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useTheme } from '../context/ThemeContext';
import { lookupTenants, authenticate, ApiError } from 'armada-ai-client';
import { lookupAllTenants } from '../lib/tenantLookup';
import type { TenantListEntry } from 'armada-ai-client/types/models';
import AccountClosedNotice, { closedAccount, type ClosedAccount } from './AccountClosedNotice';
import LanguageSelector from './shared/LanguageSelector';

type Step = 'email' | 'tenant' | 'password';
type LoginMode = 'email' | 'code' | 'token';
type RevealField = 'password' | 'code' | 'token';

/** The Admiral answered and did not take what was entered. */
class SignInRefusedError extends Error {}

export default function LoginFlow() {
  const { login } = useAuth();
  const { t, locale } = useLocale();
  const { darkMode, toggleTheme } = useTheme();
  const [mode, setMode] = useState<LoginMode>('email');
  const [step, setStep] = useState<Step>('email');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');
  const [accessToken, setAccessToken] = useState('');
  const [tenants, setTenants] = useState<TenantListEntry[]>([]);
  const [selectedTenant, setSelectedTenant] = useState<TenantListEntry | null>(null);
  const [error, setError] = useState('');
  const [closed, setClosed] = useState<ClosedAccount | null>(null);
  const [busy, setBusy] = useState(false);
  const [revealedField, setRevealedField] = useState<RevealField | null>(null);

  function beginReveal(field: RevealField) {
    setRevealedField(field);
  }

  function endReveal() {
    setRevealedField(null);
  }

  async function handleEmailSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      const found = await lookupAllTenants(email, lookupTenants);
      if (found.length === 0) {
        setError(t('No tenants found for this email.'));
      } else if (found.length === 1) {
        setSelectedTenant(found[0]);
        setStep('password');
      } else {
        setTenants(found);
        setStep('tenant');
      }
    } catch {
      setError(t('Failed to look up tenants.'));
    } finally {
      setBusy(false);
    }
  }

  function handleTenantSelect(tenantId: string) {
    const tenant = tenants.find(t => t.id === tenantId) ?? null;
    setSelectedTenant(tenant);
  }

  function handleTenantContinue() {
    if (!selectedTenant) {
      setError(t('Please select a tenant.'));
      return;
    }
    setError('');
    setStep('password');
  }

  async function handlePasswordSubmit(e: FormEvent) {
    e.preventDefault();
    if (!selectedTenant) return;
    setError('');
    setClosed(null);
    setBusy(true);
    try {
      const result = await authenticate({ email, password, tenantId: selectedTenant.id, locale, client: 'Dashboard' });
      const refused = closedAccount(result);
      setClosed(refused);
      if (refused) return;
      if (!result.success || !result.token) throw new SignInRefusedError();
      await login(result.token, result.generatedPassword ? password : undefined);
    } catch (err) {
      setError(err instanceof ApiError && err.status === 429
        ? t('Too many failed sign-in attempts. Wait a few minutes and try again.')
        : err instanceof ApiError || err instanceof SignInRefusedError
          ? `${t('The email or password is not right. Check both and try again. If you forgot the password, an administrator can set a new one for you.')} ${t('An administrator whom nobody can help runs {{command}} on the computer of the Admiral.', { command: 'armada server reset-admin' })}`
          : t('Could not reach the server. Check the address, the port, and your connection.'));
    } finally {
      setBusy(false);
    }
  }

  async function handleCodeSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      const result = await authenticate({ code: code.trim(), locale, client: 'Dashboard' });
      const refused = closedAccount(result);
      setClosed(refused);
      if (refused) return;
      if (!result.success || !result.token) throw new SignInRefusedError();
      await login(result.token);
    } catch (err) {
      setError(err instanceof ApiError && err.status === 429
        ? t('Too many failed sign-in attempts. Wait a few minutes and try again.')
        : t('The code is not right, was used already, or has expired.'));
    } finally {
      setBusy(false);
    }
  }

  async function handleTokenSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setBusy(true);
    try {
      await login(accessToken.trim());
    } catch {
      setError(t('Token sign-in failed.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login-container">
      <div className="login-card">
        <img src={darkMode ? '/img/logo-light-grey.png' : '/img/logo-dark-grey.png'} alt="Armada" className="login-logo" onError={(e) => { (e.target as HTMLImageElement).style.display = 'none'; }} />
        <h1>Armada</h1>
        <LanguageSelector className="login-language-select" showLabel />

        <div className="login-mode-tabs" role="group" aria-label={t('Sign-in method')}>
          <button
            className={`login-mode-tab${mode === 'email' ? ' active' : ''}`} aria-pressed={mode === 'email'}
            onClick={() => { setMode('email'); setError(''); }}
            type="button"
            title={t('Sign in with your email address and password. You pick the tenant if the email belongs to more than one.')}
          >
            {t('Email Login')}
          </button>
          <button
            className={`login-mode-tab${mode === 'code' ? ' active' : ''}`} aria-pressed={mode === 'code'}
            onClick={() => { setMode('code'); setError(''); }}
            type="button"
            title={t('Sign in with a code that works once, such as the one a new Admiral prints at its first start.')}
          >
            {t('One-time code')}
          </button>
          <button
            className={`login-mode-tab${mode === 'token' ? ' active' : ''}`} aria-pressed={mode === 'token'}
            onClick={() => { setMode('token'); setError(''); }}
            type="button"
            title={t('Sign in with a personal token instead of a password. Acts that only a signed-in person may do stay closed.')}
          >
            {t('Token Login')}
          </button>
        </div>

        {error && <div className="login-error">{error}</div>}
        {closed && <AccountClosedNotice account={closed} />}

        {mode === 'code' && (
          <form onSubmit={handleCodeSubmit}>
            <label htmlFor="code" title={t('The code works once. A new Admiral prints one at its first start and keeps it in first-sign-in.txt in its data directory.')}>{t('One-time code')}</label>
            <div className="login-secret-field">
              <input
                id="code"
                type={revealedField === 'code' ? 'text' : 'password'}
                value={code}
                onChange={e => setCode(e.target.value)}
                placeholder={t('Paste your one-time code')}
                title={t('The code works once. A new Admiral prints one at its first start and keeps it in first-sign-in.txt in its data directory.')}
                autoComplete="off"
                required
                autoFocus
              />
              <button
                type="button"
                className="login-secret-toggle"
                aria-label={revealedField === 'code' ? t('Hide code') : t('Show code')}
                title={t('Press and hold to show it; it hides again when you let go.')}
                onPointerDown={(e) => { e.preventDefault(); beginReveal('code'); }}
                onPointerUp={endReveal}
                onPointerLeave={endReveal}
                onPointerCancel={endReveal}
                onBlur={endReveal}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6-10-6-10-6z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
              </button>
            </div>
            <button type="submit" disabled={busy}>{busy ? t('Signing in...') : t('Sign In')}</button>
          </form>
        )}

        {mode === 'token' && (
          <form onSubmit={handleTokenSubmit}>
            <label htmlFor="token" title={t('A personal token you created under Settings, Credentials. It identifies you and your tenant.')}>{t('Token')}</label>
            <div className="login-secret-field">
              <input
                id="token"
                type={revealedField === 'token' ? 'text' : 'password'}
                value={accessToken}
                onChange={e => setAccessToken(e.target.value)}
                placeholder={t('Paste your token')}
                title={t('A personal token you created under Settings, Credentials. It identifies you and your tenant.')}
                autoComplete="off"
                required
                autoFocus
              />
              <button
                type="button"
                className="login-secret-toggle"
                aria-label={revealedField === 'token' ? t('Hide token') : t('Show token')}
                title={t('Press and hold to show it; it hides again when you let go.')}
                onPointerDown={(e) => { e.preventDefault(); beginReveal('token'); }}
                onPointerUp={endReveal}
                onPointerLeave={endReveal}
                onPointerCancel={endReveal}
                onBlur={endReveal}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6-10-6-10-6z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
              </button>
            </div>
            <button type="submit" disabled={busy}>{busy ? t('Connecting...') : t('Sign In')}</button>
          </form>
        )}

        {mode === 'email' && step === 'email' && (
          <form onSubmit={handleEmailSubmit}>
            <label htmlFor="email" title={t('The email address of your Armada user. It is used to find the tenants you belong to.')}>{t('Email')}</label>
            <input id="email" type="email" value={email} onChange={e => setEmail(e.target.value)} placeholder={t('you@company.com')} title={t('The email address of your Armada user. It is used to find the tenants you belong to.')} required autoFocus />
            <button type="submit" disabled={busy} title={t('Look up the tenants this email belongs to, then ask for the password.')}>{busy ? t('Looking up...') : t('Continue')}</button>
          </form>
        )}

        {mode === 'email' && step === 'tenant' && (
          <form onSubmit={(e) => { e.preventDefault(); handleTenantContinue(); }}>
            <label htmlFor="tenant-select" title={t('This email has accounts in several tenants. Pick the one to sign in to; each tenant has its own fleets, vessels and data.')}>{t('Tenant')}</label>
            <select
              className="login-select"
              id="tenant-select"
              value={selectedTenant?.id ?? ''}
              onChange={e => handleTenantSelect(e.target.value)}
              title={t('This email has accounts in several tenants. Pick the one to sign in to; each tenant has its own fleets, vessels and data.')}
              onKeyDown={e => { if (e.key === 'Enter' && selectedTenant) { e.preventDefault(); handleTenantContinue(); } }}
              required
              autoFocus
            >
              <option value="">{t('Select a tenant...')}</option>
              {tenants.map(t => (
                <option key={t.id} value={t.id}>{t.name}</option>
              ))}
            </select>
            <div className="login-actions">
              <button type="submit" disabled={!selectedTenant || busy} title={t('Continue to the password for the selected tenant.')}>
                {t('Continue')}
              </button>
              <button type="button" className="link-btn" onClick={() => { setSelectedTenant(null); setStep('email'); }} title={t('Go back and enter a different email address.')}>
                {t('Back')}
              </button>
            </div>
          </form>
        )}

        {mode === 'email' && step === 'password' && (
          <form onSubmit={handlePasswordSubmit}>
            <div className="login-context">
              {t('Signing in as {{email}} to {{tenant}}', { email, tenant: selectedTenant?.name ?? '' })}
            </div>
            <label htmlFor="password" title={t('The password for this user in the selected tenant. Repeated failures lock sign-in for a few minutes.')}>{t('Password')}</label>
            <div className="login-secret-field">
              <input
                id="password"
                type={revealedField === 'password' ? 'text' : 'password'}
                value={password}
                onChange={e => setPassword(e.target.value)}
                placeholder={t('Password')}
                title={t('The password for this user in the selected tenant. Repeated failures lock sign-in for a few minutes.')}
                required
                autoFocus
              />
              <button
                type="button"
                className="login-secret-toggle"
                aria-label={revealedField === 'password' ? t('Hide password') : t('Show password')}
                title={t('Press and hold to show the password; it hides again when you let go.')}
                onPointerDown={(e) => { e.preventDefault(); beginReveal('password'); }}
                onPointerUp={endReveal}
                onPointerLeave={endReveal}
                onPointerCancel={endReveal}
                onBlur={endReveal}
              >
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                  <path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6-10-6-10-6z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
              </button>
            </div>
            <button type="submit" disabled={busy} title={t('Sign in to the selected tenant and open the dashboard.')}>{busy ? t('Signing in...') : t('Sign In')}</button>
            <button type="button" className="link-btn" onClick={() => { setStep('email'); setPassword(''); setClosed(null); }} title={t('Go back and enter a different email address.')}>{t('Back')}</button>
          </form>
        )}
        <div className="login-footer">
          <a href="https://github.com/jchristn/armada" target="_blank" rel="noopener noreferrer" className="github-link" title={t('Open the Armada source code, issues and documentation on GitHub in a new tab.')}>
            <svg width="18" height="18" viewBox="0 0 24 24" fill="currentColor"><path d="M12 0C5.37 0 0 5.37 0 12c0 5.31 3.435 9.795 8.205 11.385.6.105.825-.255.825-.57 0-.285-.015-1.23-.015-2.235-3.015.555-3.795-.735-4.035-1.41-.135-.345-.72-1.41-1.23-1.695-.42-.225-1.02-.78-.015-.795.945-.015 1.62.87 1.845 1.23 1.08 1.815 2.805 1.305 3.495.99.105-.78.42-1.305.765-1.605-2.67-.3-5.46-1.335-5.46-5.925 0-1.305.465-2.385 1.23-3.225-.12-.3-.54-1.53.12-3.18 0 0 1.005-.315 3.3 1.23.96-.27 1.98-.405 3-.405s2.04.135 3 .405c2.295-1.56 3.3-1.23 3.3-1.23.66 1.65.24 2.88.12 3.18.765.84 1.23 1.905 1.23 3.225 0 4.605-2.805 5.625-5.475 5.925.435.375.81 1.095.81 2.22 0 1.605-.015 2.895-.015 3.3 0 .315.225.69.825.57A12.02 12.02 0 0 0 24 12c0-6.63-5.37-12-12-12z"/></svg>
          </a>
          <span style={{ fontSize: '0.75em', color: 'var(--text-dim)', opacity: 0.6 }} title={t('Version of this dashboard build.')}>v{__APP_VERSION__}</span>
          <button className="login-theme-toggle" onClick={toggleTheme} title={darkMode ? t('Switch to the light color theme. The choice is remembered in this browser.') : t('Switch to the dark color theme. The choice is remembered in this browser.')}>
            {darkMode ? '\u2600' : '\u263E'}
          </button>
        </div>
      </div>
    </div>
  );
}
