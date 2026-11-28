import { useEffect, useState } from 'react';
import { setRuntimeLoginApiKey } from '@dashboard/api/client';
import { loginIdentity } from '@dashboard/lib/runtimeLogins';
import type { RuntimeLogin, RuntimeLoginApiKeyResult } from '@dashboard/types/models';
import { AppText, Banner, BottomSheet, Button, FormActions, TextField } from '../../../components/ui';
import { useLocale } from '../../../i18n/LocaleContext';
import { useNotifications } from '../../../notifications/NotificationContext';
import { loginErrorText } from './loginsModel';

/**
 * Set or rotate an API key login's key (PUT /api/v1/runtime-logins/{id}/api-key). The key is typed into a secure
 * field, sent once, written on the login's host, and cleared from the form; the app only ever shows the four
 * character preview the server returns.
 */
export function ApiKeySheet({ open, login, onClose, onSaved }: {
  open: boolean;
  login: RuntimeLogin;
  onClose: () => void;
  onSaved: (result: RuntimeLoginApiKeyResult) => void;
}) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [key, setKey] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (open) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- a closed sheet forgets what was typed
    setKey('');
    setError('');
  }, [open]);

  async function save() {
    if (!key.trim()) { setError(t('Paste the API key.')); return; }
    setSaving(true);
    setError('');
    try {
      const result = await setRuntimeLoginApiKey(login.id, key.trim());
      setKey('');
      pushToast('success', t('API key saved for {{name}}. It ends {{preview}}.', { name: loginIdentity(login), preview: result.apiKeyPreview ?? '????' }));
      onSaved(result);
    } catch (err: unknown) {
      setError(loginErrorText(err, t('Save failed.'), t));
    } finally {
      setSaving(false);
    }
  }

  return (
    <BottomSheet
      open={open}
      title={t('Set API key')}
      onClose={saving ? () => undefined : onClose}
      closeLabel={t('Close')}
      testID="login-key-sheet"
      footer={(
        <FormActions>
          <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={saving} />
          <Button label={saving ? t('Saving...') : t('Save')} onPress={() => void save()} busy={saving} testID="login-key-save" />
        </FormActions>
      )}
    >
      {error ? <Banner tone="danger" title={error} testID="login-key-error" /> : null}
      <AppText muted>{t('Paste an API key. It is written on the host with owner-only access and never shown again.')}</AppText>
      {login.hasApiKey ? <AppText muted>{t('The current key ends {{preview}}. Saving replaces it on the next launch.', { preview: login.apiKeyPreview ?? '????' })}</AppText> : null}
      <TextField
        label={t('API key')}
        value={key}
        onChangeText={setKey}
        secret
        revealLabel={t('Show')}
        hideLabel={t('Hide')}
        autoComplete="off"
        textContentType="none"
        importantForAutofill="no"
        testID="login-key-input"
      />
    </BottomSheet>
  );
}
