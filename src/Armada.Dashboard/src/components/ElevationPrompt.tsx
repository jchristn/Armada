import { useEffect, useRef, useState, type FormEvent } from 'react';
import { configureClient, ELEVATION_REQUIRED_CODE, PERSON_ONLY_CODE, type PasswordFailure } from 'armada-ai-client';
import { useLocale } from '../context/LocaleContext';
import DialogShell from './shared/DialogShell';

interface Question {
  failure: PasswordFailure | null;
  answer: (password: string | null) => void;
}

/**
 * Asks for the password when the Admiral refuses an act until the person proves to be present. The shared client asks once
 * for requests refused together, keeps the proof in memory and sends the act again, so pages need no code for it.
 */
export default function ElevationPrompt() {
  const { t } = useLocale();
  const [question, setQuestion] = useState<Question | null>(null);
  const [password, setPassword] = useState('');
  const words = useRef(t);
  words.current = t;

  useEffect(() => {
    configureClient({
      askPassword: (failure) => new Promise((resolve) => {
        setPassword('');
        setQuestion({ failure, answer: resolve });
      }),
      refusalMessage: (code) => {
        if (code === PERSON_ONLY_CODE) return words.current('Only a signed-in person can do this. Sign in with your email and password, then try again.');
        if (code === ELEVATION_REQUIRED_CODE) return words.current('Nothing was changed. This needs your password.');
        return null;
      },
    });
    return () => configureClient({ askPassword: null, refusalMessage: null });
  }, []);

  function finish(value: string | null) {
    question?.answer(value);
    setQuestion(null);
    setPassword('');
  }

  function submit(e: FormEvent) {
    e.preventDefault();
    // A dialog that opened over a form must not submit that form too.
    e.stopPropagation();
    if (password) finish(password);
  }

  return (
    <DialogShell
      open={question !== null}
      title={t('Enter your password again')}
      onClose={() => finish(null)}
      dismissible={false}
      zIndex={12000}
      className="elevation-prompt"
      footer={<>
        <button type="button" className="btn" onClick={() => finish(null)}>{t('Cancel')}</button>
        <button type="submit" form="elevation-prompt-form" className="btn btn-primary">{t('Continue')}</button>
      </>}
    >
      <form id="elevation-prompt-form" className="form-stack" onSubmit={submit}>
        <p>{t('This act needs proof that you are present. You are asked again after a while without such an act.')}</p>
        {question?.failure && (
          <div className="alert alert-warning" role="alert">
            {question.failure === 'locked' ? t('Too many failed sign-in attempts. Wait a few minutes and try again.') : t('The password is not right.')}
          </div>
        )}
        <label className="form-field">
          <span className="form-label">{t('Password')}</span>
          <input type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} title={t('The password you sign in with. It is sent to the Admiral once and not kept.')} required autoFocus />
        </label>
      </form>
    </DialogShell>
  );
}
