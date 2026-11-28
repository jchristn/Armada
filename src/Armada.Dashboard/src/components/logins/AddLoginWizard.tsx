import { useEffect, useState } from 'react';
import {
  adoptRuntimeLogin, apiErrorMessage, createRuntimeLogin, discoverRuntimeLogins, getDoctor, getInstalledRuntimes, getRuntimeLoginSignIn, importRuntimeLogin, listHarbors,
} from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import type { DoctorCheck, Harbor, RuntimeLogin, RuntimeLoginCandidate, RuntimeLoginSignIn } from '../../types/models';
import {
  ADD_LOGIN_METHODS, ADD_LOGIN_METHOD_HINT, ADD_LOGIN_METHOD_TEXT, API_KEY_RUNTIMES, LOGIN_STATUS_TEXT, addLoginFormError, buildAdoptRequest,
  buildCreateLoginRequest, emptyAddLoginForm, installedRuntimes, loginIdentity, runtimeLabel, runtimeLoginErrorDetail, runtimeLoginErrorText,
  type AddLoginForm, type AddLoginMethod, type RuntimeInstallState,
} from '../../lib/runtimeLogins';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import ApiKeyInput from './ApiKeyInput';
import DiscoveryCards from './DiscoveryCards';
import SignInCommands from './SignInCommands';
import VerifyPoller from './VerifyPoller';
import LoginIdentity from './LoginIdentity';
import LoginStatusBadge from './LoginStatusBadge';
import './LoginsPages.css';

export type WizardStep = 'host' | 'harness' | 'details' | 'signin' | 'verify' | 'done';

interface AddLoginWizardProps {
  open: boolean;
  onClose: () => void;
  /** Called whenever a login is created or adopted (the list reloads); the wizard stays open on its next step. */
  onCreated: (login: RuntimeLogin) => void;
  /** Open on discovery for the Admiral host (the empty state's "Discover" action). */
  initialStep?: 'host' | 'harness';
  /** Offered once the login is signed in: the page closes the wizard and opens Bind captains for it. */
  onBindCaptains?: (login: RuntimeLogin) => void;
}

const STEP_ORDER: WizardStep[] = ['host', 'harness', 'details', 'signin', 'verify'];

/**
 * The "+ Add login" wizard: host, then harness (only those installed on the host), then name and method, then for a
 * sign-in the exact command per shell, then Verify with polling. Discovery cards on the harness step adopt a login
 * already on the host in one click. Every step has Back (until the login exists), Cancel and a clear next action.
 */
export default function AddLoginWizard({ open, onClose, onCreated, initialStep = 'host', onBindCaptains }: AddLoginWizardProps) {
  const { t } = useLocale();
  const [step, setStep] = useState<WizardStep>(initialStep);
  const [form, setForm] = useState<AddLoginForm>(emptyAddLoginForm());
  const [harbors, setHarbors] = useState<Harbor[] | null>(null);
  const [install, setInstall] = useState<RuntimeInstallState[] | null>(null);
  const [created, setCreated] = useState<RuntimeLogin | null>(null);
  const [signIn, setSignIn] = useState<RuntimeLoginSignIn | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!open) return;
    setStep(initialStep);
    setForm(emptyAddLoginForm());
    setCreated(null);
    setSignIn(null);
    setError('');
    setHarbors(null);
    listHarbors().then(setHarbors).catch(() => setHarbors([]));
  }, [open, initialStep]);

  // Which harnesses the chosen host has, read again whenever the host changes.
  useEffect(() => {
    if (!open || step !== 'harness') return;
    let live = true;
    setInstall(null);
    const harbor = form.harborId ? (harbors ?? []).find((h) => h.id === form.harborId) ?? null : null;
    if (form.harborId) {
      setInstall(installedRuntimes({ harbor: harbor ?? { capabilities: [] } }));
      return;
    }
    // The Admiral host reports its harnesses like a Harbor does (1.6.0); an older server falls back to the doctor
    // checks and discovery, which leave some harnesses unchecked.
    getInstalledRuntimes()
      .then((inventory) => { if (live) setInstall(installedRuntimes({ harbor: { capabilities: inventory.runtimes ?? [] } })); })
      .catch(() => Promise.all([
        getDoctor().catch((): DoctorCheck[] => []),
        discoverRuntimeLogins(null).then((r) => r.candidates ?? []).catch((): RuntimeLoginCandidate[] => []),
      ]).then(([doctor, candidates]) => { if (live) setInstall(installedRuntimes({ harbor: null, doctor, candidates })); }));
    return () => { live = false; };
  }, [open, step, form.harborId, harbors]);

  if (!open) return null;

  const set = (patch: Partial<AddLoginForm>) => setForm((f) => ({ ...f, ...patch }));
  const hostName = form.harborId ? (harbors ?? []).find((h) => h.id === form.harborId)?.name ?? form.harborId : t('Admiral host');

  function friendlyError(err: unknown, fallback: string): string {
    const detail = runtimeLoginErrorDetail(err);
    const known = detail ? runtimeLoginErrorText(detail.code) : null;
    return known ? t(known) : apiErrorMessage(err, t(fallback));
  }

  async function submitDetails() {
    const problem = addLoginFormError(form);
    if (problem) { setError(t(problem)); return; }
    setBusy(true);
    setError('');
    try {
      if (form.method === 'hostDefault') {
        const login = await adoptRuntimeLogin(buildAdoptRequest(form.name, form.runtime, form.harborId || null, null));
        setCreated(login);
        onCreated(login);
        setStep('done');
        return;
      }
      let login = await createRuntimeLogin(buildCreateLoginRequest(form));
      setCreated(login);
      onCreated(login);
      setForm((f) => ({ ...f, apiKey: '' }));
      if (form.method === 'signIn') {
        setSignIn(null);
        setStep('signin');
        getRuntimeLoginSignIn(login.id).then(setSignIn).catch((err: unknown) => setError(friendlyError(err, 'Could not load the sign-in command.')));
        return;
      }
      if (form.method === 'import') {
        try {
          login = await importRuntimeLogin(login.id, { source: 'CurrentLogin' });
          setCreated(login);
          onCreated(login);
          setStep('done');
        } catch (err: unknown) {
          setError(friendlyError(err, 'Import failed.'));
          setStep('done');
        }
        return;
      }
      setStep('verify');
    } catch (err: unknown) {
      setError(friendlyError(err, 'Could not create the login.'));
    } finally {
      setBusy(false);
    }
  }

  const visible = STEP_ORDER.filter((s) => s !== 'signin' || form.method === 'signIn');
  const stepIndex = Math.max(0, visible.indexOf(step === 'done' ? 'verify' : step));
  const stepLabels: Record<WizardStep, string> = {
    host: t('Host'), harness: t('Harness'), details: t('Account'), signin: t('Sign in'), verify: t('Verify'), done: t('Done'),
  };

  function back() {
    setError('');
    if (step === 'harness') setStep('host');
    else if (step === 'details') setStep('harness');
  }

  function next() {
    setError('');
    if (step === 'host') setStep('harness');
    else if (step === 'harness') {
      if (!form.runtime) { setError(t('Choose a harness.')); return; }
      if (form.method === 'apiKey' && !API_KEY_RUNTIMES.includes(form.runtime)) set({ method: 'signIn' });
      setStep('details');
    } else if (step === 'details') void submitDetails();
    else if (step === 'signin') setStep('verify');
  }

  const nextLabel: Partial<Record<WizardStep, string>> = {
    host: t('Next: choose the harness'),
    harness: t('Next: name the login'),
    details: form.method === 'hostDefault' ? t('Adopt login') : form.method === 'import' ? t('Create and import') : t('Create login'),
    signin: t('I have signed in: verify'),
  };

  // Once the login is signed in, the next job is almost always to put a captain on it: offer that right here.
  const ready = !!created && created.status === 'SignedIn' && (step === 'verify' || step === 'done');
  const footer = (
    <>
      {(step === 'harness' || step === 'details') && <button type="button" className="btn" onClick={back} disabled={busy}>{t('Back')}</button>}
      {nextLabel[step] && <button type="button" className="btn btn-primary" onClick={next} disabled={busy || (step === 'harness' && !form.runtime)}>{busy ? t('Working...') : nextLabel[step]}</button>}
      {ready && onBindCaptains && created && (
        <button type="button" className="btn btn-primary" onClick={() => onBindCaptains(created)} title={t('Choose captains that run as this login.')}>{t('Next: bind captains')}</button>
      )}
      {step === 'done' || step === 'verify'
        ? <button type="button" className="btn" onClick={onClose}>{ready || step === 'done' ? t('Done') : t('Close')}</button>
        : <button type="button" className="btn" onClick={onClose} disabled={busy}>{created ? t('Close') : t('Cancel')}</button>}
    </>
  );

  return (
    <DialogShell open size="lg" title={t('Add login')} subtitle={created ? `${loginIdentity(created)} · ${runtimeLabel(created.runtime)} · ${hostName}` : t('A vendor account a captain can run as, on one host.')} onClose={onClose} dismissible={!busy} footer={footer}>
      <ol className="wizard-steps" aria-label={t('Steps')}>
        {visible.map((s, i) => (
          <li key={s} className={i === stepIndex ? 'current' : i < stepIndex ? 'complete' : ''} aria-current={i === stepIndex ? 'step' : undefined}>
            <span className="wizard-step-num" aria-hidden="true">{i < stepIndex ? '✓' : i + 1}</span> {stepLabels[s]}
          </li>
        ))}
      </ol>

      {step === 'host' && (
        <fieldset className="wizard-choices">
          <legend>{t('Where does this account sign in?')}</legend>
          <p className="text-dim">{t('A login lives on one host. Captains that launch on that host can run as it.')}</p>
          {harbors === null && <LoadingIndicator compact label={t('Loading Harbors...')} />}
          <label className={`wizard-choice${form.harborId === '' ? ' selected' : ''}`}>
            <input type="radio" name="login-host" checked={form.harborId === ''} onChange={() => set({ harborId: '', runtime: '' })} />
            <span><strong>{t('Admiral host')}</strong><span className="text-dim">{t('The machine the Admiral runs on.')}</span></span>
          </label>
          {(harbors ?? []).map((h) => {
            const offline = h.connectionStatus !== 'Connected' && h.connectionStatus !== 'Degraded';
            return (
              <label key={h.id} className={`wizard-choice${form.harborId === h.id ? ' selected' : ''}${offline ? ' disabled' : ''}`} title={offline ? t('This Harbor is not connected. Start it to add a login there.') : undefined}>
                <input type="radio" name="login-host" checked={form.harborId === h.id} disabled={offline} onChange={() => set({ harborId: h.id, runtime: '' })} />
                <span><strong>{h.name}</strong><span className="text-dim">{[h.osPlatform, t(h.connectionStatus)].filter(Boolean).join(' · ')}</span></span>
              </label>
            );
          })}
        </fieldset>
      )}

      {step === 'harness' && (
        <>
          <fieldset className="wizard-choices wizard-grid">
            <legend>{t('Which harness is the account for on {{host}}?', { host: hostName })}</legend>
            {install === null && <LoadingIndicator compact label={t('Checking which harnesses are installed...')} />}
            {(install ?? []).map((state) => {
              const disabled = state.installed === false;
              const hint = state.installed === false
                ? t('Not installed on this host: {{detail}}', { detail: state.detail ?? t('the CLI was not found') })
                : state.installed === null ? t('Not checked on this host. Make sure the CLI is installed before you sign in.') : t('Installed');
              return (
                <label key={state.runtime} className={`wizard-choice${form.runtime === state.runtime ? ' selected' : ''}${disabled ? ' disabled' : ''}`} title={hint}>
                  <input type="radio" name="login-runtime" disabled={disabled} checked={form.runtime === state.runtime} onChange={() => set({ runtime: state.runtime })} />
                  <span><strong>{runtimeLabel(state.runtime)}</strong><span className="text-dim">{state.installed === true ? t('Installed') : state.installed === false ? t('Not installed') : t('Not checked')}</span></span>
                </label>
              );
            })}
          </fieldset>
          <p className="text-dim">{t('Already signed in on this host? Adopt it below instead of signing in again.')}</p>
          <DiscoveryCards harborId={form.harborId || null} runtime={form.runtime || undefined} onAdopted={(login) => { setCreated(login); onCreated(login); setStep('done'); }} />
        </>
      )}

      {step === 'details' && (
        <div className="login-form">
          <div className="login-field">
            <label htmlFor="wizard-login-name">{t('Name')}</label>
            <input id="wizard-login-name" value={form.name} maxLength={64} onChange={(e) => set({ name: e.target.value })} placeholder={t('for example personal@example.com')} autoFocus />
            <small className="text-dim">{t('Use the account email as the name to get a warning when a sign-in lands on a different account.')}</small>
          </div>
          <fieldset className="wizard-choices">
            <legend>{t('How does it get its account?')}</legend>
            {ADD_LOGIN_METHODS.map((method: AddLoginMethod) => {
              const disabled = method === 'apiKey' && !API_KEY_RUNTIMES.includes(form.runtime);
              return (
                <label key={method} className={`wizard-choice${form.method === method ? ' selected' : ''}${disabled ? ' disabled' : ''}`}>
                  <input type="radio" name="login-method" checked={form.method === method} disabled={disabled} onChange={() => set({ method })} />
                  <span><strong>{t(ADD_LOGIN_METHOD_TEXT[method])}</strong><span className="text-dim">{disabled ? t('This harness does not take an API key login.') : t(ADD_LOGIN_METHOD_HINT[method])}</span></span>
                </label>
              );
            })}
          </fieldset>
          {form.method === 'apiKey' && <ApiKeyInput id="wizard-login-key" value={form.apiKey} onChange={(apiKey) => set({ apiKey })} />}
          {form.method === 'directory' && (
            <div className="login-field">
              <label htmlFor="wizard-login-dir">{t('Directory on the host')}</label>
              <input id="wizard-login-dir" className="mono" value={form.configDirectory} onChange={(e) => set({ configDirectory: e.target.value })} placeholder="~/.armada/logins/work" />
              <small className="text-dim">{t('Written the way the host writes paths. Armada uses it in place and never moves it.')}</small>
            </div>
          )}
          <details className="wizard-advanced">
            <summary>{t('Limits and notes')}</summary>
            <div className="login-field">
              <label htmlFor="wizard-login-cap">{t('Maximum concurrent missions')}</label>
              <input id="wizard-login-cap" type="number" min={1} max={64} step={1} value={form.maxConcurrentMissions} placeholder={t('Unlimited')} onChange={(e) => set({ maxConcurrentMissions: e.target.value })} />
              <small className="text-dim">{t('Most missions at once across every captain on this login, 1 to 64. Empty means unlimited.')}</small>
            </div>
            <div className="login-field">
              <label htmlFor="wizard-login-notes">{t('Notes')}</label>
              <textarea id="wizard-login-notes" rows={2} value={form.notes} onChange={(e) => set({ notes: e.target.value })} />
            </div>
          </details>
        </div>
      )}

      {step === 'signin' && created && (
        signIn ? <SignInCommands signIn={signIn} runtime={created.runtime} /> : !error && <LoadingIndicator compact label={t('Loading the sign-in command...')} />
      )}

      {step === 'verify' && created && (
        <>
          {created.mode === 'ApiKey' && <p className="text-dim">{t('Key stored on the host. It ends in {{preview}}.', { preview: created.apiKeyPreview ?? '????' })}</p>}
          <VerifyPoller loginId={created.id} onVerified={(login) => { setCreated(login); onCreated(login); }} onFinishLater={onClose} />
        </>
      )}

      {step === 'done' && created && (
        <div className="wizard-done">
          <LoginIdentity login={created} link detail={`${runtimeLabel(created.runtime)} · ${hostName}`} />
          <LoginStatusBadge status={created.status} title={created.statusDetail} />
          <p className="text-dim">
            {created.status === 'SignedIn'
              ? t('Ready. Bind captains to it now, or later from the captain form or the login page.')
              : t('The login is {{status}}. Open it to sign in or verify when you are ready.', { status: t(LOGIN_STATUS_TEXT[created.status] ?? created.status) })}
          </p>
        </div>
      )}

      {error && <p className="alert alert-error" role="alert">{error}</p>}
    </DialogShell>
  );
}
