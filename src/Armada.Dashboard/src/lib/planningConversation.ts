import { createConversation } from 'armada-ai-client';
import { conversationPath, type AskNavigationState } from './askNavigation';

/** Opens a dashboard path with router state (react-router's navigate fits it). */
export type PlanningNavigate = (path: string, options: { state: AskNavigationState }) => void;

/** What a page asks for when it opens a conversation to plan some work. */
export interface PlanningConversationRequest {
  /** Title of the new conversation. */
  title: string;
  /** Vessel the conversation reads (a reading dock), when the work has one. */
  vesselId?: string | null;
  /** Backlog item the conversation is about, when there is one. */
  objectiveId?: string | null;
  /** First message, left in the composer for the operator to edit and send. */
  prompt: string;
}

/**
 * Planning happens in a conversation since 2.0.0: create one with the built-in executive on the work's vessel and
 * open it with the planning prompt as a draft. Throws what createConversation throws.
 */
export async function openPlanningConversation(navigate: PlanningNavigate, request: PlanningConversationRequest): Promise<string> {
  const conversation = await createConversation({
    title: request.title,
    vesselId: request.vesselId || null,
    objectiveId: request.objectiveId || null,
  });
  const state: AskNavigationState = { draft: request.prompt };
  navigate(conversationPath(conversation.id), { state });
  return conversation.id;
}
