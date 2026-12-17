import { ApiError } from '@armada/client';
import { sessionRequest, type ServerSession, type SessionFetch } from '../api/serverSession';
import { LEGACY_TIER_UP_CATEGORY, type PushCategory, type PushDevice, type PushDeviceRegisterRequest, type PushTestResult } from './types';

/**
 * /api/v1/push/devices for one session. Bodies use the server's PascalCase names; responses are camelized. Every call
 * takes an explicit session so a background profile's device can be removed too.
 */
export interface PushApi {
  register: (session: ServerSession, body: PushDeviceRegisterRequest) => Promise<PushDevice>;
  updateCategories: (session: ServerSession, deviceId: string, categories: PushCategory[]) => Promise<PushDevice>;
  remove: (session: ServerSession, deviceId: string) => Promise<void>;
  sendTest: (session: ServerSession, deviceId: string) => Promise<PushTestResult>;
}

/**
 * Sends a list of categories. An Admiral on 1.x refuses the 2.0 name of the tier-up category, and this call also
 * reaches servers the app is not signed in to, so it is sent again under the old name when the new one is refused.
 */
async function sendCategories<T>(categories: PushCategory[] | null, send: (categories: string[] | null) => Promise<T>): Promise<T> {
  try {
    return await send(categories);
  } catch (err) {
    if (!(err instanceof ApiError) || (err.status !== 400 && err.status !== 500) || !categories?.includes('MissionTieredUp')) throw err;
    return send(categories.map((category) => (category === 'MissionTieredUp' ? LEGACY_TIER_UP_CATEGORY : category)));
  }
}

export function createPushApi(fetchImpl?: SessionFetch): PushApi {
  return {
    register: (session, body) => sendCategories(body.categories ?? null, (categories) => sessionRequest<PushDevice>(session, 'POST', '/api/v1/push/devices', {
      Platform: body.platform,
      ExpoPushToken: body.expoPushToken,
      DeviceName: body.deviceName ?? null,
      AppVersion: body.appVersion ?? null,
      Locale: body.locale ?? null,
      Categories: categories,
    }, fetchImpl)),
    updateCategories: (session, deviceId, categories) =>
      sendCategories(categories, (names) => sessionRequest<PushDevice>(session, 'PUT', `/api/v1/push/devices/${encodeURIComponent(deviceId)}`, { Categories: names }, fetchImpl)),
    remove: (session, deviceId) =>
      sessionRequest<void>(session, 'DELETE', `/api/v1/push/devices/${encodeURIComponent(deviceId)}`, undefined, fetchImpl),
    sendTest: (session, deviceId) =>
      sessionRequest<PushTestResult>(session, 'POST', `/api/v1/push/devices/${encodeURIComponent(deviceId)}/test`, undefined, fetchImpl),
  };
}

export const pushApi: PushApi = createPushApi();
