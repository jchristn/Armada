import { useState, type ReactNode } from 'react';
import { apiErrorMessage, updateRuntimeLogin, verifyRuntimeLogin } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import type { RuntimeLogin, RuntimeLoginDeleteResult, RuntimeLoginDrainResult } from '../../types/models';
import DrainLoginDialog from './DrainLoginDialog';
import { LOGIN_STATUS_TEXT, loginIdentity, runtimeLoginErrorDetail, runtimeLoginErrorText } from '../../lib/runtimeLogins';
import JsonViewer from '../shared/JsonViewer';
import DeleteLoginDialog from './DeleteLoginDialog';
import LoginEditModal from './LoginEditModal';
import SignInHelpDialog from './SignInHelpDialog';

export interface LoginActions {
  /** The dialogs the actions open; render once in the page. */
  dialogs: ReactNode;
  /** Ids of logins with a verify in flight. */
  verifying: ReadonlySet<string>;
  verify: (login: RuntimeLogin) => Promise<void>;
  toggleActive: (login: RuntimeLogin) => Promise<void>;
  edit: (login: RuntimeLogin) => void;
  remove: (login: RuntimeLogin) => void;
  signIn: (login: RuntimeLogin) => void;
  json: (login: RuntimeLogin) => void;
}

interface Options {
  hostLabel: (login: RuntimeLogin) => string;
  /** A login changed (saved, verified, drained); the page reloads it. */
  onChanged: (login: RuntimeLogin) => void;
  onDeleted: (result: RuntimeLoginDeleteResult) => void;
  onError: (message: string) => void;
}

/** Row and page actions shared by the Logins tab and the login page: verify, drain or activate, edit, delete, sign-in help, JSON. */
export function useLoginActions({ hostLabel, onChanged, onDeleted, onError }: Options): LoginActions {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [editing, setEditing] = useState<RuntimeLogin | null>(null);
  const [deleting, setDeleting] = useState<RuntimeLogin | null>(null);
  const [draining, setDraining] = useState<RuntimeLogin | null>(null);
  const [signingIn, setSigningIn] = useState<RuntimeLogin | null>(null);
  const [jsonLogin, setJsonLogin] = useState<RuntimeLogin | null>(null);
  const [verifying, setVerifying] = useState<Set<string>>(new Set());

  function friendly(err: unknown, fallback: string): string {
    const detail = runtimeLoginErrorDetail(err);
    const known = detail ? runtimeLoginErrorText(detail.code) : null;
    return known ? t(known) : apiErrorMessage(err, t(fallback));
  }

  async function verify(login: RuntimeLogin) {
    setVerifying((s) => new Set(s).add(login.id));
    try {
      const result = await verifyRuntimeLogin(login.id);
      pushToast(result.status === 'SignedIn' ? 'success' : 'warning', t('{{name}}: {{status}}', { name: loginIdentity(result), status: t(LOGIN_STATUS_TEXT[result.status] ?? result.status) }));
      onChanged(result);
    } catch (err: unknown) {
      onError(friendly(err, 'Verify failed.'));
    } finally {
      setVerifying((s) => { const next = new Set(s); next.delete(login.id); return next; });
    }
  }

  function drained(login: RuntimeLogin, result: RuntimeLoginDrainResult) {
    const running = result.runningMissionCount ?? result.runningMissionIds.length;
    if (result.changed === false) pushToast('info', t('{{name}} was already drained. Missions still running: {{count}}.', { name: loginIdentity(login), count: running }));
    else pushToast('warning', result.idle
      ? t('{{name}} drained. No missions are running on it.', { name: loginIdentity(login) })
      : t('{{name}} drained. {{count}} mission(s) still running will finish first.', { name: loginIdentity(login), count: running }));
    onChanged({ ...login, active: false });
  }

  async function toggleActive(login: RuntimeLogin) {
    try {
      if (login.active) {
        // Draining stops every captain on the login from taking work, so it is confirmed and names them first.
        setDraining(login);
      } else {
        const saved = await updateRuntimeLogin(login.id, { active: true });
        pushToast('success', t('{{name}} is active again.', { name: loginIdentity(login) }));
        onChanged(saved);
      }
    } catch (err: unknown) {
      onError(friendly(err, 'Save failed.'));
    }
  }

  const dialogs = (
    <>
      <LoginEditModal
        login={editing}
        hostLabel={editing ? hostLabel(editing) : ''}
        onClose={() => setEditing(null)}
        onSaved={(saved) => { setEditing(null); pushToast('success', t('Login "{{name}}" saved.', { name: saved.name })); onChanged(saved); }}
      />
      <DeleteLoginDialog
        login={deleting}
        onClose={() => setDeleting(null)}
        onDeleted={(result) => {
          const name = deleting ? loginIdentity(deleting) : result.loginId;
          setDeleting(null);
          pushToast('warning', result.captainIds.length > 0
            ? (result.replacementLoginId
              ? t('Login {{name}} deleted. {{count}} captain(s) moved to the replacement login.', { name, count: result.captainIds.length })
              : t('Login {{name}} deleted. {{count}} captain(s) use the host default login now.', { name, count: result.captainIds.length }))
            : t('Login {{name}} deleted.', { name }));
          onDeleted(result);
        }}
      />
      <DrainLoginDialog
        login={draining}
        onClose={() => setDraining(null)}
        onDrained={(result) => { const login = draining; setDraining(null); if (login) drained(login, result); }}
      />
      <SignInHelpDialog login={signingIn} onClose={() => setSigningIn(null)} onVerified={(login) => onChanged(login)} />
      <JsonViewer open={!!jsonLogin} title={jsonLogin ? t('Login: {{name}}', { name: jsonLogin.name }) : ''} id={jsonLogin?.id} data={jsonLogin} onClose={() => setJsonLogin(null)} />
    </>
  );

  return {
    dialogs,
    verifying,
    verify,
    toggleActive,
    edit: setEditing,
    remove: setDeleting,
    signIn: setSigningIn,
    json: setJsonLogin,
  };
}
