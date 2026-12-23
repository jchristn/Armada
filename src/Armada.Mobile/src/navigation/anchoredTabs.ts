import type { NavigationAction, NavigationState, PartialState, Router } from 'expo-router/react-navigation';

interface NestedParams {
  screen?: unknown;
  initial?: boolean;
}

interface NavigatePayload {
  name?: string;
  params?: NestedParams;
}

/**
 * Keeps every tab's root screen at the bottom of its stack when a link opens a screen in a tab that has not been
 * shown yet. Expo Router turns `router.push('/server')` from the Executives tab into a navigation of the tab
 * navigator to `(more)` with `{ screen: 'server' }`. React Navigation then builds the new stack from that screen
 * alone and ignores the stack's anchor (`unstable_settings.initialRouteName`) unless the call passed `withAnchor`,
 * which none of the app's 200 or so calls do. The stack became [Settings] with no back arrow, and a tap on its tab
 * had no root to return to: the More tab "just took you to Settings" after What Changed opened at sign-in.
 *
 * Marking such a navigation `initial: false` makes the new stack start at its anchor and push the screen on top,
 * exactly as a deep link does. Tabs that are already showing a stack are left alone (the screen is pushed there).
 */
export function anchorUnvisitedTabs<State extends NavigationState, Action extends NavigationAction>(original: Router<State, Action>): Partial<Router<State, Action>> {
  return {
    getStateForAction(state: State, action: Action, options) {
      return original.getStateForAction(state, withAnchor(state, action), options);
    },
  };
}

function withAnchor<Action extends NavigationAction>(state: NavigationState, action: Action): Action {
  if (action.type !== 'NAVIGATE' && action.type !== 'JUMP_TO' && action.type !== 'PUSH') return action;
  const payload = action.payload as NavigatePayload | undefined;
  const params = payload?.params;
  if (!payload?.name || !params || typeof params.screen !== 'string' || params.initial !== undefined) return action;
  const route = state.routes.find((r) => r.name === payload.name);
  if (!route || hasStack(route.state)) return action;
  return { ...action, payload: { ...payload, params: { ...params, initial: false } } };
}

function hasStack(nested: NavigationState | PartialState<NavigationState> | undefined): boolean {
  return !!nested && Array.isArray(nested.routes) && nested.routes.length > 0;
}
