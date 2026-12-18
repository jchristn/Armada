import { useId, useMemo, useState } from 'react';
import { apiErrorMessage, openRuntimeLoginTerminal } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLoginSignIn } from 'armada-ai-client/types/models';
import { HOST_PLATFORM_LABELS, SHELL_LABELS, localizedSignInNotes, orderSignInCommands, runtimeLoginErrorDetail, signInHints } from '../../lib/runtimeLogins';
import CopyButton from '../shared/CopyButton';
import './LoginsPages.css';

interface SignInCommandsProps {
  signIn: RuntimeLoginSignIn;
  runtime: string;
  /** The caller may manage the login (tenant admin); only then is Open sign-in terminal offered. */
  canManage?: boolean;
}

type TerminalState = { kind: 'idle' } | { kind: 'opening' } | { kind: 'opened' } | { kind: 'notOpened'; message: string | null; command: string | null } | { kind: 'error'; message: string };

/**
 * The exact command that signs a login in on its host, one tab per shell with the host platform's preferred shell
 * first, a copy control, the server's notes and the harness's own guidance. Armada never runs the command.
 */
export default function SignInCommands({ signIn, runtime, canManage = true }: SignInCommandsProps) {
  const { t } = useLocale();
  const [terminal, setTerminal] = useState<TerminalState>({ kind: 'idle' });

  async function openTerminal() {
    setTerminal({ kind: 'opening' });
    try {
      const result = await openRuntimeLoginTerminal(signIn.loginId);
      setTerminal(result.opened ? { kind: 'opened' } : { kind: 'notOpened', message: result.message ?? null, command: result.command ?? null });
    } catch (err: unknown) {
      const code = runtimeLoginErrorDetail(err)?.code;
      setTerminal({ kind: 'error', message: code === 'RuntimeLoginUnsupportedOnHost' ? t('This host cannot open a terminal. Copy the command instead.') : apiErrorMessage(err, t('Could not open a terminal on the host.')) });
    }
  }
  const baseId = useId();
  const commands = useMemo(() => orderSignInCommands(signIn.commands, signIn.hostPlatform), [signIn]);
  const [selected, setSelected] = useState(0);
  const current = commands[Math.min(selected, commands.length - 1)];
  const hints = [...signInHints(runtime).map((h) => t(h)), ...localizedSignInNotes(signIn, t)];

  return (
    <div className="signin-commands">
      <p className="text-dim signin-intro">
        {t('Run this in a terminal on the login\'s host ({{platform}}), finish the sign-in, then verify.', { platform: t(HOST_PLATFORM_LABELS[signIn.hostPlatform] ?? signIn.hostPlatform) })}
      </p>
      {commands.length === 0 ? (
        <p className="alert alert-error" role="alert">{t('The host returned no sign-in command for this harness. Sign in with the harness\'s own command in the directory below, then verify.')}</p>
      ) : (
        <>
          <div className="signin-tabs" role="tablist" aria-label={t('Shell')}>
            {commands.map((command, index) => (
              <button
                key={command.shell}
                type="button"
                role="tab"
                id={`${baseId}-tab-${index}`}
                aria-selected={index === selected}
                aria-controls={`${baseId}-panel`}
                className={`signin-tab${index === selected ? ' active' : ''}`}
                onClick={() => setSelected(index)}
              >
                {SHELL_LABELS[command.shell] ?? command.shell}
              </button>
            ))}
          </div>
          <div className="signin-command" role="tabpanel" id={`${baseId}-panel`} aria-labelledby={`${baseId}-tab-${selected}`}>
            <code className="mono">{current.command}</code>
            <CopyButton text={current.command} title="Copy command" />
          </div>
        </>
      )}
      {signIn.configDirectory && (
        <div className="signin-dir text-dim">
          <span>{t('Login directory')}: </span>
          <code className="mono">{signIn.configDirectory}</code>
          <CopyButton text={signIn.configDirectory} title="Copy directory" />
        </div>
      )}
      {hints.length > 0 && (
        <ul className="signin-hints">
          {hints.map((hint) => <li key={hint}>{hint}</li>)}
        </ul>
      )}
      {signIn.canOpenTerminal && canManage && (
        <div className="signin-terminal">
          <button
            type="button"
            className="btn btn-sm"
            disabled={terminal.kind === 'opening'}
            onClick={() => void openTerminal()}
            title={t('Open a terminal on the login\'s host with the sign-in command ready. Finish the sign-in there, then verify.')}
          >
            {terminal.kind === 'opening' ? t('Opening...') : t('Open sign-in terminal')}
          </button>
          <span className="signin-terminal-status" role="status" aria-live="polite">
            {terminal.kind === 'opened' && <span className="text-dim">{t('A terminal opened on the host. Finish the sign-in there, then verify.')}</span>}
            {terminal.kind === 'notOpened' && (
              <span className="text-dim">
                {terminal.message ? `${terminal.message} ` : ''}{t('No terminal opened. Run the command yourself.')}
                {terminal.command && <> <code className="mono">{terminal.command}</code> <CopyButton text={terminal.command} title="Copy command" /></>}
              </span>
            )}
          </span>
          {terminal.kind === 'error' && <p className="alert alert-error" role="alert">{terminal.message}</p>}
        </div>
      )}
    </div>
  );
}
