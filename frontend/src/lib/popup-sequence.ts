export const POPUP_SEQUENCE_EVENT = "niv-popup-sequence-change";

export const COOKIE_CONSENT_KEY = "niv_cookie_consent";
export const LOCATION_PREFERENCE_KEY = "niv_location_preference";

export function notifyPopupSequenceChange() {
  window.dispatchEvent(new Event(POPUP_SEQUENCE_EVENT));
}

export function hasCookiePreference() {
  try {
    return Boolean(localStorage.getItem(COOKIE_CONSENT_KEY));
  } catch {
    return false;
  }
}

export function hasLocationPreference() {
  try {
    return Boolean(localStorage.getItem(LOCATION_PREFERENCE_KEY));
  } catch {
    return false;
  }
}

let cookieSettingsOpen = false;

export function setCookieSettingsOpen(value: boolean) {
  cookieSettingsOpen = value;
}

export function areCookieSettingsOpen() {
  return cookieSettingsOpen;
}
