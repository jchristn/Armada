// Stand-in for expo-secure-store in the web build made for store screenshots only (build-web-for-screenshots.sh).
// expo-secure-store has no web version; this keeps the session in the page's localStorage, which is fine for a
// throwaway headless browser and never for a real user. The app itself never ships a web build.
export const AFTER_FIRST_UNLOCK = 0;
export const AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY = 1;
export const WHEN_UNLOCKED = 2;
export const WHEN_UNLOCKED_THIS_DEVICE_ONLY = 3;
export const getItemAsync = async (key) => localStorage.getItem('store-shots.' + key);
export const setItemAsync = async (key, value) => { localStorage.setItem('store-shots.' + key, value); };
export const deleteItemAsync = async (key) => { localStorage.removeItem('store-shots.' + key); };
export const canUseBiometricAuthentication = () => false;
export const isAvailableAsync = async () => true;
