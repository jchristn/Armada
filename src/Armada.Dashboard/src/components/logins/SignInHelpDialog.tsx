import { useEffect, useState } from 'react';
import { apiErrorMessage, getRuntimeLoginSignIn } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLogin, RuntimeLoginSignIn } from 'armada-ai-client/types/models';
import { loginIdentity, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';
import SignInCommands from './SignInCommands';
import VerifyPoller from './VerifyPoller';

interface SignInHelpDialogProps {
  login: RuntimeLogin | null;
  onClose: () => void;
  onVerified: (login: RuntimeLogin) => void;
}

/** Sign-in help for an existing login: the host's commands with copy, then Verify with polling. */
export default function SignInHelpDialog({ login, onClose, onVerified }: SignInHelpDialogProps) {
  const { t } = useLocale();
  const [signIn, setSignIn] = useState<RuntimeLoginSignIn | null>(null);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!login) return;
    let live = true;
    setSignIn(null);
    setError('');
    getRuntimeLoginSignIn(login.id).then((result) => { if (live) setSignIn(result); }).catch((err: unknown) => {
      if (!live) return;
      const detail = runtimeLoginErrorDetail(err);
      const known = detail ? runtimeLoginErrorText(detail.code) : null;
      setError(known ? t(known) : apiErrorMessage(err, t('Could not load the sign-in command.')));
    });
    return () => { live = false; };
  }, [login, t]);

  if (!login) return null;
  return (
    <DialogShell
      open
      size="lg"
      title={t('Sign in {{name}}', { name: loginIdentity(login) })}
      onClose={onClose}
      footer={<button type="button" className="btn" onClick={onClose}>{t('Close')}</button>}
    >
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      {!signIn && !error && <LoadingIndicator compact label={t('Loading the sign-in command...')} />}
      {signIn && <SignInCommands signIn={signIn} runtime={login.runtime} />}
      <h4>{t('Verify')}</h4>
      <VerifyPoller loginId={login.id} autoStart={false} onVerified={onVerified} />
    </DialogShell>
  );
}
