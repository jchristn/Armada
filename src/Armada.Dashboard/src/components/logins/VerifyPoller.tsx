import { useCallback, useEffect, useRef, useState } from 'react';
import { apiErrorMessage, verifyRuntimeLogin } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLogin } from 'armada-ai-client/types/models';
import { LOGIN_STATUS_TEXT, VERIFY_POLL_INTERVAL_MS, VERIFY_POLL_TIMEOUT_MS, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import { accountMismatch } from '../../lib/loginsTab';
import LoginIdentity from './LoginIdentity';
import './LoginsPages.css';

interface VerifyPollerProps {
  loginId: string;
  /** Start polling on mount (the wizard's last step); otherwise the operator presses Verify. */
  autoStart?: boolean;
  intervalMs?: number;
  timeoutMs?: number;
  onVerified?: (login: RuntimeLogin) => void;
  /** Close the flow and leave the login Unverified; it can be verified later from the Logins tab. */
  onFinishLater?: () => void;
  /** Already-translated label of the first start button (default "Verify now"). */
  startLabel?: string;
}

type PollState = 'idle' | 'running' | 'verified' | 'timedOut' | 'stopped' | 'failed';

/**
 * Probes a login on its host until the harness reports it signed in, showing the attempt and elapsed time, with
 * Stop, and on timeout a message that says what to do and offers Try again and Finish later.
 */
export default function VerifyPoller({
  loginId, autoStart = true, intervalMs = VERIFY_POLL_INTERVAL_MS, timeoutMs = VERIFY_POLL_TIMEOUT_MS, onVerified, onFinishLater, startLabel,
}: VerifyPollerProps) {
  const { t } = useLocale();
  const [state, setState] = useState<PollState>('idle');
  const [attempt, setAttempt] = useState(0);
  const [elapsedMs, setElapsedMs] = useState(0);
  const [last, setLast] = useState<RuntimeLogin | null>(null);
  const [error, setError] = useState('');
  const runRef = useRef(0);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const startedRef = useRef(0);
  const verifiedRef = useRef(onVerified);
  verifiedRef.current = onVerified;
  // Translations come through a ref so a new `t` on re-render never restarts a running poll.
  const tRef = useRef(t);
  tRef.current = t;

  const stopTimers = () => { if (timerRef.current) clearTimeout(timerRef.current); timerRef.current = null; };

  const start = useCallback(() => {
    stopTimers();
    const run = ++runRef.current;
    const startedAt = Date.now();
    startedRef.current = startedAt;
    setState('running');
    setAttempt(0);
    setElapsedMs(0);
    setError('');
    const tick = async (n: number) => {
      if (run !== runRef.current) return;
      setAttempt(n);
      setElapsedMs(Date.now() - startedAt);
      try {
        const login = await verifyRuntimeLogin(loginId);
        if (run !== runRef.current) return;
        setLast(login);
        if (login.status === 'SignedIn') {
          setState('verified');
          verifiedRef.current?.(login);
          return;
        }
      } catch (err: unknown) {
        if (run !== runRef.current) return;
        const detail = runtimeLoginErrorDetail(err);
        // Host operations missing or the host unreachable will not fix themselves inside the poll window.
        if (detail && (detail.code === 'RuntimeLoginOperationsUnavailable' || detail.code === 'RuntimeLoginUnavailable')) {
          setError(tRef.current(runtimeLoginErrorText(detail.code) ?? 'Verify failed.'));
          setState('failed');
          return;
        }
        setError(apiErrorMessage(err, tRef.current('Verify failed.')));
      }
      const elapsed = Date.now() - startedAt;
      setElapsedMs(elapsed);
      if (elapsed + intervalMs > timeoutMs) { setState('timedOut'); return; }
      timerRef.current = setTimeout(() => { void tick(n + 1); }, intervalMs);
    };
    void tick(1);
  }, [loginId, intervalMs, timeoutMs]);

  const stop = () => { runRef.current++; stopTimers(); setState('stopped'); };

  // The elapsed time counts every second while polling, not only when a result comes back.
  useEffect(() => {
    if (state !== 'running') return;
    const ticker = setInterval(() => setElapsedMs(Date.now() - startedRef.current), 1000);
    return () => clearInterval(ticker);
  }, [state]);

  useEffect(() => {
    if (autoStart) start();
    return () => { runRef.current++; stopTimers(); };
  }, [autoStart, start]);

  const seconds = Math.round(elapsedMs / 1000);
  const percent = Math.min(100, Math.round((elapsedMs / timeoutMs) * 100));
  const status = last ? t(LOGIN_STATUS_TEXT[last.status] ?? last.status) : t('Not checked yet');

  return (
    <div className="verify-poller" aria-live="polite">
      {state === 'running' && (
        <>
          <p><span className="verify-spinner" aria-hidden="true" /> {t('Checking the login on its host (attempt {{attempt}}, {{seconds}} s)...', { attempt, seconds })}</p>
          <div className="verify-progress" role="progressbar" aria-label={t('Time until verification gives up')} aria-valuemin={0} aria-valuemax={100} aria-valuenow={percent}>
            <span style={{ width: `${percent}%` }} />
          </div>
          <p className="text-dim">{t('Last result: {{status}}. Armada checks again every {{interval}} seconds for up to {{minutes}} minutes.', { status, interval: Math.round(intervalMs / 1000), minutes: Math.round(timeoutMs / 60000) })}</p>
          <div className="verify-actions"><button type="button" className="btn btn-sm" onClick={stop}>{t('Stop')}</button></div>
        </>
      )}
      {state === 'verified' && last && (
        <div className="alert alert-success verify-result" role="status">
          <strong>{t('Signed in.')}</strong>
          <LoginIdentity login={last} detail={last.accountPlan ?? null} />
          {accountMismatch(last) && (
            <p className="login-warning" role="alert">{t('The account {{account}} does not match the login name {{name}}. If you signed in to the wrong account in the browser, sign out there and run the sign-in command again.', { account: last.accountEmail ?? '', name: last.name })}</p>
          )}
        </div>
      )}
      {state === 'timedOut' && (
        <div className="alert alert-warning" role="alert">
          <p>{t('The login is still not signed in after {{minutes}} minutes ({{status}}). Finish the sign-in in the terminal, then try again. You can also finish later and verify from the Logins tab.', { minutes: Math.round(timeoutMs / 60000), status })}</p>
          {last?.statusDetail && <p className="text-dim">{last.statusDetail}</p>}
        </div>
      )}
      {state === 'failed' && <div className="alert alert-error" role="alert">{error}</div>}
      {state === 'stopped' && <p className="text-dim">{t('Stopped. The login stays as it was; verify it whenever the sign-in is done.')}</p>}
      {error && state === 'running' && <p className="text-dim">{error}</p>}
      {(state === 'idle' || state === 'timedOut' || state === 'stopped' || state === 'failed') && (
        <div className="verify-actions">
          <button type="button" className="btn btn-primary btn-sm" onClick={start}>{state === 'idle' ? (startLabel ?? t('Verify now')) : t('Try again')}</button>
          {onFinishLater && <button type="button" className="btn btn-sm" onClick={onFinishLater}>{t('Finish later')}</button>}
        </div>
      )}
    </div>
  );
}
