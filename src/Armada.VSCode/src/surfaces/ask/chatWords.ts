/*
 * The words of the chat page: the host translates them and sends them with each state, because the page has no catalog
 * and may open before the catalog has loaded. A word with {{placeholders}} is filled in by the page. Pure, for tests.
 */

import { t, tf } from '../../i18n';

/** Every fixed string the chat page shows, in the display language, for a chat with this executive. */
export function chatWords(speaker: string): Record<string, string> {
  return {
    approve: t('Approve'), deny: t('Deny'), allow: t('Approve and allow from now on'), snooze: t('Snooze'), allowOnce: t('Allow once'),
    frozen: t('Frozen'), desk: t('Open the desk'),
    placeholder: tf('Write to {{name}}', { name: speaker }), empty: t('Ask about your fleet, missions, captains and failures, or ask it to send out work. It asks you before it does what it may not do on its own.'),
    openInEditor: t('Open in an editor tab'), quick: t('Quick actions'), history: t('Earlier conversations'), newConversation: t('New conversation'),
    settings: t('Conversation settings'), captain: t('Captain'), noCaptain: t('Any free captain'),
    captainHint: t('The captain (AI agent) that answers in this conversation. Changing it applies to the next message; no captain means only quick actions work.'),
    cliTools: t('CLI tools'), inherit: t('Inherit'), askInArmada: t('Ask in Armada'), refuse: t('Refuse'), bypass: t('Bypass (no prompts)'),
    cliHint: t('What happens when the captain wants to run a command, edit a file or fetch a page that needs permission. Inherit uses the captain\'s setting, then the server default.'),
    location: t('Where the captain runs'), runOn: t('Run on'), server: t('Armada server'),
    runOnHint: t('A Harbor runs the captain on that machine, so it sees the files there. The Armada server runs it on the server.'),
    folder: t('Folder'), folderHint: t('The folder the captain works in on that machine. Questions about files and the current directory are answered from there.'),
    chooseFolder: t('Change...'), clearFolder: t('Clear'), noFolder: t('a temporary folder'),
    message: t('Message'), hint: t('Enter to send, Shift+Enter for a new line'), stop: t('Stop'), send: t('Send'),
    notConnected: t('Not connected'), connectHint: t('Connect to an Armada Admiral to ask questions.'), connect: t('Connect'), older: t('Load earlier messages'),
    mine: t('Your message'), sending: t('sending'), queued: t('queued'), runTool: t('Run a tool: {{name}}'), proposed: t('Proposed action: {{name}}'),
    charactersSoFar: t('{{count}} characters so far'),
    toolRunning: t('Running'), toolFailed: t('Failed'), toolDone: t('Done'),
    sendAnswer: t('Send the answer'), sendingAnswer: t('Sending...'), dismiss: t('Dismiss'),
    dismissHint: t('Close these questions without an answer. The executive goes on when you write to it.'),
    chooseOne: t('Choose one'), chooseSeveral: t('Choose one or more'), clearChoice: t('Clear the choice'), recommended: t('Recommended'),
    other: t('Other: answer in your own words, or add to your choice'), yourAnswer: t('Your answer'), position: t('Question {{number}} of {{total}}'), next: t('Next'), back: t('Back'),
    suggestAttention: t('What needs my attention right now?'), suggestToday: t('Summarize what my captains worked on today'),
    suggestFailure: t('Why did the most recent mission fail?'), suggestVessels: t('Which vessels have the most failures this week?'),
  };
}
