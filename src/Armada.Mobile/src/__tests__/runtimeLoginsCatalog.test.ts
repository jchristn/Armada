import fs from 'fs';
import path from 'path';
import catalog from '../../../Armada.Core/Resources/i18n/armada.json';
import {
  HOST_PLATFORM_LABELS, LOGIN_ATTENTION_TEXT, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, LOGIN_STATUS_TEXT, runtimeLoginErrorText, signInHints,
} from '@dashboard/lib/runtimeLogins';
import { CAPTAIN_TARGET_MODE_HINT, CAPTAIN_TARGET_MODE_TEXT, STRATEGY_TEXT, STRICT_TOOLTIP } from '@dashboard/lib/captainTarget';
import { previewBlockAdvice } from '@dashboard/lib/captainTargetPreview';
import { LOGIN_BLOCKER_KEYS } from '@dashboard/lib/assignmentAdvice';
import { LOGIN_SELECTION_KEYS } from '@dashboard/lib/usageSelection';
import { BAND_TEXT } from '../components/app/CaptainTargetPicker';
import { CATEGORY_TEXT } from '../push/categoryLabels';
import { LOGIN_REASON_KEY_LIST } from '../screens/captains/logins/loginsMobile';

/**
 * Every string the 1.6.0 runtime login and captain target screens of the app render has a translation in every
 * locale the app ships, with its placeholders intact and no em-dashes. Source files are scanned for t('...') calls;
 * the shared lib records cover the strings rendered through t(variable).
 */
const SRC = path.join(__dirname, '..');
const FILES = [
  'screens/captains/logins',
  'components/app/CaptainTargetPicker.tsx',
  'screens/operations/mission/SelectionExplanationView.tsx',
  'screens/operations/voyage/voyageAssignments.ts',
  'screens/system/RuntimeLoginSettingsSection.tsx',
];

function sources(): string[] {
  return FILES.flatMap((rel) => {
    const full = path.join(SRC, rel);
    if (fs.statSync(full).isDirectory()) return fs.readdirSync(full).filter((f) => /\.tsx?$/.test(f)).map((f) => fs.readFileSync(path.join(full, f), 'utf8'));
    return [fs.readFileSync(full, 'utf8')];
  });
}

const CALL = /\bt\(\s*'((?:[^'\\]|\\.)*)'/g;

/** Keys added to the screens that existed before 1.6.0 (scanning those whole files would report their older gaps). */
const EDITED_SCREEN_KEYS = [
  'Who runs it', 'Manage logins', 'This choice runs the first step. Later steps use their captain below, their stage target or the usual routing.',
  'Who runs every step of every mission in this voyage. It overrides the employees\' captain priorities. Automatic leaves the choice to normal routing by employee and tier.',
  'Who runs this mission', 'Use the voyage choice', 'Choose who runs this mission', 'Every mission',
  'Who this voyage asked to run its work, by employee. Strict assignments wait for their match; the others fall back to the usual routing when it is busy.',
  'Runs as {{account}}', 'Lost because: {{reason}}', 'Runner-up: {{captain}}', 'Runtime login', 'Cooldown ends {{time}}', 'Login', 'Logins',
  'Captains on this login wait until it is signed in and active.', 'Selection strategy', 'Server setting', 'Captain',
  'Match only this one captain (1.6.0). Combined with the other fields, which must also match. Any matches every captain.',
  'Match only captains bound to this runtime login (1.6.0), so this priority uses that account. Any matches every login, including the host default.',
  'Matches no captain today', 'Captains matching now: {{count}}',
  'How this employee picks among captains that match: First available takes the first free one, Lowest usage takes the captain whose login has the most allowance left, Drain one login first uses up one login before the next. Server setting uses Settings > Server > Captain selection.',
  'Runtime login renewal failed', 'Automatic renewal of a runtime login failed twice. Sign it in again on its host before it expires.',
  'Runtime login expired', 'Runtime login signed out', 'Login "{{name}}" needs to sign in again. Its captains wait until it is verified.',
];

const RENEWAL_KEYS = ['Not needed', 'Renewed', 'Skipped: a mission was running', 'Rejected: sign in again', 'Failed'];

function keys(): string[] {
  const found = new Set<string>();
  for (const text of sources()) {
    for (const m of text.matchAll(CALL)) {
      const key = m[1].replace(/\\'/g, '\'');
      if (key.trim()) found.add(key);
    }
  }
  const records = [LOGIN_STATUS_TEXT, LOGIN_ATTENTION_TEXT, LOGIN_MODE_TEXT, LOGIN_MODE_HINT, HOST_PLATFORM_LABELS, CAPTAIN_TARGET_MODE_TEXT, CAPTAIN_TARGET_MODE_HINT, STRATEGY_TEXT, BAND_TEXT] as Record<string, string>[];
  for (const record of records) for (const value of Object.values(record)) found.add(value);
  found.add(STRICT_TOOLTIP);
  for (const runtime of ['ClaudeCode', 'Codex', 'Antigravity', 'Gemini']) for (const hint of signInHints(runtime)) found.add(hint);
  for (const code of ['RuntimeLoginMismatch', 'RuntimeLoginConflict', 'RuntimeLoginInUse', 'RuntimeLoginBusy', 'RuntimeLoginOperationsUnavailable', 'RuntimeLoginUnavailable', 'DuplicateEntity']) {
    const text = runtimeLoginErrorText(code);
    if (text) found.add(text);
  }
  for (const code of ['LoginSignedOut', 'LoginConcurrencyLimit', 'LoginCooldown', 'AccountQuotaExhausted', 'LoginMismatch', 'NoEligibleCaptain', 'CaptainConcurrencyLimit', 'Other']) {
    const advice = previewBlockAdvice(code);
    found.add(advice.text);
    if (advice.fixLabel) found.add(advice.fixLabel);
  }
  for (const key of [...LOGIN_BLOCKER_KEYS, ...LOGIN_SELECTION_KEYS, ...EDITED_SCREEN_KEYS, ...RENEWAL_KEYS]) found.add(key);
  // The push category of runtime login notifications (Preferences > Notifications).
  found.add(CATEGORY_TEXT.RuntimeLogin.label);
  found.add(CATEGORY_TEXT.RuntimeLogin.description);
  for (const key of LOGIN_REASON_KEY_LIST) found.add(key);
  // Platform product names are not translated ("macOS"); the catalog may still carry them.
  for (const name of ['macOS', 'Windows', 'Linux']) found.delete(name);
  return [...found].sort();
}

type Pack = { terms?: Record<string, string>; phrases?: Record<string, string>; sections?: Record<string, string> };
const locales = (catalog as unknown as { locales: Record<string, Pack> }).locales;

function placeholders(text: string): string {
  return (text.match(/\{\{[\w.]+\}\}/g) ?? []).sort().join(',');
}

describe('runtime login and captain target translations', () => {
  const all = keys();

  it('finds the strings it checks', () => {
    expect(all.length).toBeGreaterThan(150);
    expect(all).toContain('Who runs it');
    expect(all).toContain('Copy command');
  });

  it('every string is in every locale with its placeholders and no em-dash', () => {
    const problems: string[] = [];
    for (const [code, pack] of Object.entries(locales)) {
      for (const key of all) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key];
        if (!value) { problems.push(`${code}: missing ${key}`); continue; }
        if (placeholders(value) !== placeholders(key)) problems.push(`${code}: placeholders differ in ${key}`);
        if (value.includes('\u2014')) problems.push(`${code}: em-dash in ${key}`);
      }
    }
    expect(problems).toEqual([]);
  });

  it('the English source strings carry no em-dash', () => {
    expect(all.filter((key) => key.includes('\u2014'))).toEqual([]);
  });
});
