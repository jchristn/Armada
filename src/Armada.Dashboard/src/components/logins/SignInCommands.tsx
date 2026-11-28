import { useId, useMemo, useState } from 'react';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLoginSignIn } from '../../types/models';
import { HOST_PLATFORM_LABELS, SHELL_LABELS, orderSignInCommands, signInHints } from '../../lib/runtimeLogins';
import CopyButton from '../shared/CopyButton';
import './LoginsPages.css';

interface SignInCommandsProps {
  signIn: RuntimeLoginSignIn;
  runtime: string;
}

/**
 * The exact command that signs a login in on its host, one tab per shell with the host platform's preferred shell
 * first, a copy control, the server's notes and the harness's own guidance. Armada never runs the command.
 */
export default function SignInCommands({ signIn, runtime }: SignInCommandsProps) {
  const { t } = useLocale();
  const baseId = useId();
  const commands = useMemo(() => orderSignInCommands(signIn.commands, signIn.hostPlatform), [signIn]);
  const [selected, setSelected] = useState(0);
  const current = commands[Math.min(selected, commands.length - 1)];
  const hints = [...signInHints(runtime).map((h) => t(h)), ...signIn.notes];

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
      {signIn.canOpenTerminal && (
        <p className="text-dim signin-terminal">
          <button type="button" className="btn btn-sm" disabled title={t('This Harbor can open a terminal with the command ready, but the dashboard cannot ask it to yet. Copy the command instead.')}>{t('Open terminal on this Harbor')}</button>
          {' '}{t('Not available from the dashboard yet. Copy the command instead.')}
        </p>
      )}
    </div>
  );
}
