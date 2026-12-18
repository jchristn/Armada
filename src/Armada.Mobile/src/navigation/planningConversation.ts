import { createConversation } from 'armada-ai-client';
import { conversationHref } from './hubLinks';

/** What a screen asks for when it opens a conversation to plan some work. */
export interface PlanningConversationRequest {
  /** Title of the new conversation. */
  title: string;
  /** Vessel the conversation reads (a reading dock), when the work has one. */
  vesselId?: string | null;
  /** Backlog item the conversation is about, when there is one. */
  objectiveId?: string | null;
  /** First message, left in the composer for the person to edit and send. */
  prompt: string;
}

/**
 * Planning happens in a conversation since 2.0.0 (the dashboard's lib/planningConversation): create one with the
 * built-in executive on the work's vessel and return the link that opens it with the prompt as a draft. Throws what
 * createConversation throws.
 */
export async function openPlanningConversation(request: PlanningConversationRequest): Promise<string> {
  const conversation = await createConversation({
    title: request.title,
    vesselId: request.vesselId || null,
    objectiveId: request.objectiveId || null,
  });
  return conversationHref(conversation.id, { prompt: request.prompt });
}
