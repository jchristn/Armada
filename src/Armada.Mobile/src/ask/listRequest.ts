/**
 * A request that /executives show its conversation list the next time it is focused: a conversation pushed over it
 * was left, or an executive page's Conversations was pressed. Module state, like the last-conversation restore.
 */
let listRequested = false;

/** Ask /executives to show the conversation list the next time it is focused. */
export function requestConversationList(): void {
  listRequested = true;
}

/** True once after a request (and forgets it). */
export function claimListRequest(): boolean {
  const requested = listRequested;
  listRequested = false;
  return requested;
}
