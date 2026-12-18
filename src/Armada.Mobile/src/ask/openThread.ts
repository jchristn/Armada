/**
 * The conversation currently on screen, readable outside the Executives tab (the approval toasts skip items that
 * belong to it, since its confirm cards are already in front of the user). Set by AskProvider.
 */
let openConversationId: string | null = null;

export function setOpenAskThread(id: string | null): void {
  openConversationId = id;
}

export function getOpenAskThread(): string | null {
  return openConversationId;
}
