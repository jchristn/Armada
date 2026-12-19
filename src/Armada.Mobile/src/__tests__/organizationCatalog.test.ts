import { readFileSync, readdirSync } from 'fs';
import { join } from 'path';
import catalog from '@armada-i18n/armada.json';
import { SLICE_FIT_KEYS } from '@dashboard/lib/sliceFitWords';
import { LINEAGE_WORDS } from '@dashboard/lib/lineageSummaryWords';
import { WORKSPACE_KIND_TEXT } from '@dashboard/lib/workspaceKinds';
import { DISPUTE_CHOICES, FINDING_ACT_TEXT, FINDING_DISPOSITION_TEXT, FINDING_SEVERITY_TEXT, FINDING_STATE_TEXT, REACH_TEXT } from '@dashboard/lib/feedback';
import { FEEDBACK_KIND_TEXT, FREEZE_ACTION_TEXT } from '@dashboard/lib/feedbackWords';
import { GUARD_TEXT } from '@dashboard/lib/freezes';
import { GUARD_HELP_TEXT } from '@dashboard/lib/guards';
import { TRACK_RECORD_TEXT } from '@dashboard/lib/trackRecord';
import { CATEGORY_TEXT } from '../push/categoryLabels';
import { EXPOSURE_TEXT } from '../screens/organization/EmployeeSummary';
import { SECRET_KIND_TEXT } from '../screens/system/VaultTab';
import { EXECUTIVE_RECORD_KEYS } from '@dashboard/lib/executiveRecords';
import { NOTE_SCOPE_TEXT } from '../screens/organization/PinnedNotes';
import { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, GENERAL_NOTICE } from '../lib/duties';

const LOCALES = ['es', 'zh-Hans', 'zh-Hant', 'yue-Hant', 'ja', 'de', 'fr', 'it'];
const locales = (catalog as unknown as { locales: Record<string, { terms: Record<string, string>; phrases: Record<string, string> }> }).locales;

/** Every literal of t() in one file of the app. */
function fileLiterals(path: string): string[] {
  const text = readFileSync(join(__dirname, '..', path), 'utf8');
  return [...text.matchAll(/\bt\(\s*(?:'((?:[^'\\]|\\.)*)'|"((?:[^"\\]|\\.)*)")/g)].map((m) => (m[1] ?? m[2]).replace(/\\'/g, "'"));
}

/** Every literal of t() in the files of a folder of the app. */
function literals(folder: string): string[] {
  const dir = join(__dirname, '..', folder);
  return readdirSync(dir).filter((f) => /\.tsx?$/.test(f)).flatMap((f) => fileLiterals(join(folder, f)));
}

const placeholders = (text: string) => (text.match(/\{\{\w+\}\}/g) ?? []).sort();

describe('strings of the organization, the duties and the contract check', () => {
  it('are in every locale with their placeholders and no em-dash', () => {
    const keys = [...new Set([
      ...literals('screens/organization'), ...literals('contract'), DUTY_EXPLANATION, GENERAL_NOTICE, ...DUTIES.map((duty) => DUTY_DESCRIPTIONS[duty]),
      // AG-3.25: hire and retune requests in Needs You, Refine on a backlog item, the captain hint without planning sessions.
      ...fileLiterals('components/approvals/OrganizationRequestDetails.tsx'),
      // AG-4.29: who waits for an answer and the vault by name.
      ...fileLiterals('components/approvals/ProposalCard.tsx'), ...fileLiterals('screens/system/VaultTab.tsx'), ...Object.values(EXPOSURE_TEXT), ...Object.values(SECRET_KIND_TEXT),
      // AG-7.26: questions, disputes, limits, findings and messages, with the words the surfaces share.
      ...['EscalationCard', 'DisputeCard', 'FreezeCard', 'FeedbackFrame', 'NeedsYouCard'].flatMap((name) => fileLiterals(`components/approvals/${name}.tsx`)),
      ...fileLiterals('screens/operations/LineageFeedback.tsx'), ...Object.values(FEEDBACK_KIND_TEXT), ...Object.values(FREEZE_ACTION_TEXT), ...Object.values(REACH_TEXT),
      ...Object.values(FINDING_STATE_TEXT), ...Object.values(FINDING_SEVERITY_TEXT), ...Object.values(FINDING_DISPOSITION_TEXT), ...Object.values(FINDING_ACT_TEXT),
      ...DISPUTE_CHOICES.flatMap((choice) => [choice.label, choice.help]), ...Object.values(TRACK_RECORD_TEXT), ...Object.values(GUARD_HELP_TEXT), ...Object.values(GUARD_TEXT),
      ...Object.values(CATEGORY_TEXT).flatMap((category) => [category.label, category.description]),
      'A secret or a token is never revealed on a phone. Reveal it in the dashboard.', 'Vault',
      // AG-5.25: briefs, standing orders, wakes, agent acts, pinned notes, and what reaches a person and this phone.
      ...literals('screens/reports'), ...literals('screens/standingOrders'), ...fileLiterals('screens/activity/AgentActsList.tsx'), ...fileLiterals('screens/executives/ExecutiveDetailScreen.tsx'),
      ...fileLiterals('screens/NeedsYouScreen.tsx'), ...fileLiterals('push/DeliveryPreferencesSection.tsx'), ...fileLiterals('push/NotificationSettingsSection.tsx'), ...EXECUTIVE_RECORD_KEYS,
      ...Object.values(CATEGORY_TEXT).flatMap((text) => [text.label, text.description]), ...Object.values(NOTE_SCOPE_TEXT), 'Standing orders', 'Reports', 'Notices', 'Agent Acts', 'Wake',
      // AG-6.26: the slices of a plan, artifacts, and where a mission works.
      ...fileLiterals('components/plan/PlanSlices.tsx'), ...literals('screens/artifacts'), ...SLICE_FIT_KEYS, ...Object.values(WORKSPACE_KIND_TEXT), ...fileLiterals('screens/operations/mission/MissionAnswer.tsx'), 'No repository', 'Works on',
      // AG-9.16: what the week took, the health of the organization, scorecards, what a lineage took, capacity and usage by employee.
      ...literals('components/insights'), ...LINEAGE_WORDS,
      'Refine', 'Open a conversation with the employee that writes specifications, which refines this item and saves its summary, acceptance criteria, non-goals and rollout constraints.',
      'Most missions this captain can run at once. Blank uses the server default on create.',
    ])];
    expect(keys.length).toBeGreaterThan(80);
    const wrong: string[] = [];
    for (const locale of LOCALES) {
      for (const key of keys) {
        const value = locales[locale].phrases[key] ?? locales[locale].terms[key];
        if (!value || /\u2014/.test(value) || placeholders(value).join() !== placeholders(key).join()) wrong.push(`${locale}: ${key}`);
      }
    }
    expect(wrong).toEqual([]);
  });
});
