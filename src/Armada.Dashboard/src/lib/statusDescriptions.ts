/**
 * What each status means and what to do next, keyed by the lower-cased status (missions, voyages, captains,
 * deployments, merge entries, health checks). English source strings, translated by each client. Shared by
 * the dashboard's StatusBadge tooltip and the mobile app's status badges (accessibility hint).
 */
export const STATUS_DESCRIPTIONS: Record<string, string> = {
  pending: 'Waiting to be assigned to a captain. Next: a captain will pick this up automatically when one becomes available.',
  assigned: 'Assigned to a captain but work has not started yet. Next: the captain will begin working shortly.',
  inprogress: 'A captain is actively working on this mission. Next: wait for the captain to finish, or check the log for progress.',
  workproduced: 'The work is finished and saved on its branch. Next: a stage after it takes it over, or it lands. Open the mission to see what it waits for.',
  verifying: 'Mission work is being tested or validated. Next: wait for tests to complete, then review results.',
  pullrequestopen: 'The work waits in an open pull request. Next: review and merge the pull request. The mission then completes by itself.',
  waitingforapproval: 'Stopped until a request to run a command or take another action is decided. The work is saved. Next: approve or deny the request in Needs You, and the mission goes on.',
  awaitinganswer: 'Stopped until a question is answered or a dispute over a finding is decided. The work is saved. Next: a manager or a person decides. Open the mission to see what it waits for.',
  awaitingamendment: 'Stopped because the plan has to change. The work is saved. Next: the mission goes on when the new plan is there or the change is refused.',
  testing: 'Mission work is being tested or validated. Next: wait for tests to complete, then review results.',
  review: 'Mission work is ready for review. Next: approve (transitions to WorkProduced for landing) or deny (restart or cancel).',
  complete: 'Finished. Work that had to land has landed or went to the next stage. No action needed.',
  completed: 'Completed successfully. No action needed.',
  pendingapproval: 'Waiting for an explicit approval before execution. Next: approve to begin deployment or deny to stop it.',
  running: 'Deployment or verification is currently executing. Next: wait for completion or inspect the linked checks.',
  succeeded: 'Deployment and required verification completed successfully. Next: continue monitoring or roll back if needed.',
  verificationfailed: 'Deployment completed but post-deploy verification failed. Next: inspect verification evidence and either retry verification or roll back.',
  failed: 'Ended without success. Next: read the reason and the log, fix the cause, then restart it if the work is still needed.',
  denied: 'The deployment request was denied before execution. Next: revise the request or re-submit it for approval.',
  rollingback: 'Rollback is currently executing. Next: wait for the rollback and any rollback verification to complete.',
  rolledback: 'Rollback completed successfully. Next: investigate the underlying issue before attempting another deployment.',
  landingfailed: 'Code was produced but the merge failed (conflict, push error, etc.). Next: retry landing, or cancel and re-dispatch.',
  cancelled: 'Mission was cancelled. Next: restart if the work is still needed.',
  blocked: 'Held because a stage it depends on failed. Next: restart the failed stage to continue, or cancel the voyage.',
  open: 'Voyage is open and accepting missions. Next: missions will be dispatched to captains automatically.',
  idle: 'Captain is available. Next: it will pick up the next pending mission automatically.',
  working: 'Captain is actively executing a mission. Next: wait for completion, or check the mission log.',
  stalled: 'Captain is unresponsive -- recovery attempts exhausted. Next: stop the captain and restart it.',
  stopping: 'Captain is being stopped. Next: wait for it to finish stopping.',
  queued: 'Queued in the merge queue, waiting to be processed. Next: process the merge queue to test and land.',
  passed: 'Tests passed in the merge queue. Next: process the merge queue to land the branch.',
  landed: 'Branch has been merged into the target branch. No action needed.',
  active: 'Active and available for use. No action needed.',
  inactive: 'No longer active. Next: reactivate if needed.',
  notrun: 'Verification has not been run yet.',
  skipped: 'No verification steps were configured for this deployment.',
  partial: 'Some verification evidence exists, but not every configured verification step ran.',
  assignment: 'Captain was assigned a new mission.',
  progress: 'Progress update from a captain or the system.',
  completion: 'A captain has finished its work.',
  error: 'An error occurred during execution. Next: check the log for details.',
  pass: 'Health check passed. No action needed.',
  warn: 'Health check has warnings. Next: review the warnings and address if needed.',
  fail: 'Health check failed. Next: investigate and resolve the issue immediately.',
};

/**
 * The name of each mission status, keyed by the status as the server sends it: one name in lists, filters and the flow view.
 * English catalog keys. StatusWords.cs in Armada.Core holds the same table for the CLI and the terminal UI, and the suite
 * Services.StatusWords compares the two.
 */
export const STATUS_WORDS: Record<string, string> = {
  Pending: 'Pending',
  Assigned: 'Starting',
  InProgress: 'Working',
  WorkProduced: 'Work produced',
  PullRequestOpen: 'Pull request open',
  Testing: 'Testing',
  Review: 'Waiting for review',
  Complete: 'Complete',
  Failed: 'Failed',
  LandingFailed: 'Landing failed',
  Cancelled: 'Cancelled',
  Blocked: 'Blocked',
  Verifying: 'Verifying',
  WaitingForApproval: 'Waiting for approval',
  AwaitingAnswer: 'Waiting for an answer',
  AwaitingAmendment: 'Waiting for a new plan',
};

/** The name of a status, to be translated by the client. A status without a name of its own is returned as it is. */
export function statusName(status: string): string {
  return STATUS_WORDS[status] ?? status;
}

/** The description for a status (any casing), or '' when there is none. */
export function statusDescription(status: string | null | undefined): string {
  return STATUS_DESCRIPTIONS[(status || '').toLowerCase()] ?? '';
}
