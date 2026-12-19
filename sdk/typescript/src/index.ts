/**
 * The TypeScript client of an Armada Admiral: every REST call, its types, paging and the event socket. The parts are
 * also entry points of their own (`armada-ai-client/paging`, `/socket`, `/contract`, `/types/models`, `/types/blackbox`,
 * `/types/operator`, `/types/reliability`, `/types/storage`).
 */
export * from './api/client.ts';
export * from './api/operator.ts';
export * from './api/paging.ts';
export * from './contract.ts';
export * from './socket/armadaSocket.ts';
export type * from './types/models.ts';
export type * from './types/operator.ts';
export type * from './types/blackbox.ts';
export type * from './types/reliability.ts';
export type * from './types/storage.ts';
