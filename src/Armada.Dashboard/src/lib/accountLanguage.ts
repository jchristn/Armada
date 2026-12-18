import { updateUser } from 'armada-ai-client';
import type { UserMaster } from 'armada-ai-client/types/models';

/** Catalog texts of the account language setting, shared by the dashboard and the mobile app. */
export const ACCOUNT_LANGUAGE_LABEL = 'Your language';
export const ACCOUNT_LANGUAGE_HELP = 'The language employees write to you in, on every device. This client\'s own language is set separately. Without one, they write in English.';
export const ACCOUNT_LANGUAGE_NONE = 'Not set (English)';

/** Store a person's language on their own account ("" clears it). Every other field is sent back unchanged. */
export function saveAccountLanguage(user: UserMaster, locale: string): Promise<UserMaster> {
  return updateUser(user.id, {
    email: user.email,
    firstName: user.firstName,
    lastName: user.lastName,
    isAdmin: user.isAdmin,
    isTenantAdmin: user.isTenantAdmin,
    active: user.active,
    locale,
  });
}
