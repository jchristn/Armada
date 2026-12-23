import * as Notifications from 'expo-notifications';
import {
  configureForegroundPresentation,
  ensureAndroidChannel,
  nativePushEnvironment,
  noteDeviceToken,
  registerApproveDenyCategory,
  requestPermission,
  setBadgeCount,
} from './native';
import type { DevicePushToken, PermissionState, PushEnvironment } from './registration';

/** A notification this phone still shows in its list. */
export interface ShownNotification {
  id: string;
  data: unknown;
  /** When it was shown, in milliseconds. */
  shownAt: number;
}

/** A notification response reduced to what the app uses (the data object and which button was chosen). */
export interface PushResponse {
  data: unknown;
  actionIdentifier: string | null;
}

export interface Subscription {
  remove: () => void;
}

/** The native notification surface the push provider needs; tests supply a fake. */
export interface PushNative {
  environment: PushEnvironment;
  /** `isRetired`: pushes naming a retired (signed-out) device are not presented while the app is open. */
  configurePresentation: (isRetired: (deviceId: string) => Promise<boolean>) => void;
  registerCategory: (approveLabel: string, denyLabel: string) => Promise<void>;
  ensureChannel: (name: string) => Promise<void>;
  requestPermission: () => Promise<PermissionState>;
  setBadge: (count: number) => Promise<void>;
  /**
   * A push token the platform announced that differs from the last one seen, handed to the listener. Pass it to
   * `environment.expoToken` rather than asking the platform again.
   */
  addTokenListener: (listener: (device: DevicePushToken) => void) => Subscription;
  addResponseListener: (listener: (response: PushResponse) => void) => Subscription;
  /** Every push that arrives while the app runs, shown or not. */
  addReceivedListener: (listener: (data: unknown) => void) => Subscription;
  /** What the phone's notification list still holds for this app. */
  shown: () => Promise<ShownNotification[]>;
  dismiss: (id: string) => Promise<void>;
  getLastResponse: () => PushResponse | null;
  clearLastResponse: () => void;
}

function toResponse(response: Notifications.NotificationResponse | null): PushResponse | null {
  if (!response) return null;
  return {
    data: response.notification?.request?.content?.data ?? null,
    actionIdentifier: response.actionIdentifier ?? null,
  };
}

export const defaultPushNative: PushNative = {
  environment: nativePushEnvironment,
  configurePresentation: configureForegroundPresentation,
  registerCategory: registerApproveDenyCategory,
  ensureChannel: ensureAndroidChannel,
  requestPermission,
  setBadge: setBadgeCount,
  addTokenListener: (listener) => Notifications.addPushTokenListener((device) => {
    if (noteDeviceToken(device)) listener(device);
  }),
  addResponseListener: (listener) => Notifications.addNotificationResponseReceivedListener((response) => {
    const mapped = toResponse(response);
    if (mapped) listener(mapped);
  }),
  addReceivedListener: (listener) => Notifications.addNotificationReceivedListener((notification) => listener(notification.request.content.data)),
  shown: async () => {
    try {
      const list = await Notifications.getPresentedNotificationsAsync();
      // iOS reports seconds in some versions and milliseconds in others.
      return list.map((n) => ({ id: n.request.identifier, data: n.request.content.data, shownAt: n.date < 1e11 ? n.date * 1000 : n.date }));
    } catch {
      return [];
    }
  },
  dismiss: async (id) => {
    try { await Notifications.dismissNotificationAsync(id); } catch { /* already gone */ }
  },
  getLastResponse: () => {
    try { return toResponse(Notifications.getLastNotificationResponse()); } catch { return null; }
  },
  clearLastResponse: () => {
    try { Notifications.clearLastNotificationResponse(); } catch { /* nothing to clear */ }
  },
};
