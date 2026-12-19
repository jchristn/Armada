/*
 * Asks for the password when the Admiral refuses an act until the person proves to be present. The shared client asks once
 * for requests refused together, keeps the proof in memory and sends the act again, so commands and pages need no code
 * for it. The password goes to the Admiral and nowhere else.
 */

import * as vscode from 'vscode';
import { configureClient, ELEVATION_REQUIRED_CODE, PERSON_ONLY_CODE } from 'armada-ai-client';
import { t } from '../i18n';

/** Connects the shared client to the password box. Dispose to disconnect it. */
export function installPasswordPrompt(): vscode.Disposable {
  configureClient({
    askPassword: async (failure) => (await vscode.window.showInputBox({
      title: t('Armada: enter your password again'),
      prompt: failure === 'wrong' ? t('The password is not right. Try again.')
        : failure === 'locked' ? t('Too many failed attempts. Wait a few minutes and try again.')
          : t('This act needs proof that you are present. You are asked again after a while without such an act.'),
      password: true,
      ignoreFocusOut: true,
    })) || null,
    refusalMessage: (code) => {
      if (code === PERSON_ONLY_CODE) return t('Only a signed-in person can do this. Run "Armada: Connect" and sign in with your email and password.');
      if (code === ELEVATION_REQUIRED_CODE) return t('Nothing was changed. This needs your password.');
      return null;
    },
  });
  return new vscode.Disposable(() => configureClient({ askPassword: null, refusalMessage: null }));
}
