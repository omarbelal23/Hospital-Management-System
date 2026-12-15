// The hospital runs on Cairo time. The API sends every instant as UTC ("...Z"), so any
// screen that shows a time to a person has to convert it, and any screen where a doctor
// types a wall-clock time has to convert it back.
export const CLINIC_TIME_ZONE = 'Africa/Cairo';
export const CLINIC_TIME_LABEL = 'Cairo time (Africa/Cairo)';

const dateTimeFormatter = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short', timeZone: CLINIC_TIME_ZONE });
const dateFormatter = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: CLINIC_TIME_ZONE });
const timeFormatter = new Intl.DateTimeFormat('en-GB', { timeStyle: 'short', timeZone: CLINIC_TIME_ZONE });

export function formatClinicDateTime(value) {
  return value ? dateTimeFormatter.format(new Date(value)) : '—';
}

export function formatClinicDate(value) {
  return value ? dateFormatter.format(new Date(value)) : '—';
}

export function formatClinicTime(value) {
  return value ? timeFormatter.format(new Date(value)) : '';
}

export function clinicToday() {
  // en-CA renders as yyyy-mm-dd, which is what <input type="date"> wants.
  return new Intl.DateTimeFormat('en-CA', { timeZone: CLINIC_TIME_ZONE }).format(new Date());
}

function clinicOffsetMs(instant) {
  const parts = new Intl.DateTimeFormat('en-US', {
    timeZone: CLINIC_TIME_ZONE, hour12: false,
    year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit',
  }).formatToParts(instant).reduce((all, part) => ({ ...all, [part.type]: part.value }), {});
  const asClinicWallClock = Date.UTC(Number(parts.year), Number(parts.month) - 1, Number(parts.day),
    Number(parts.hour) % 24, Number(parts.minute), Number(parts.second));
  return asClinicWallClock - instant.getTime();
}

/** Turns a "2026-12-20T09:00" clinic wall-clock value into the UTC instant the API stores. */
export function clinicWallClockToUtcIso(value) {
  if (!value) return null;
  const wallClock = new Date(`${value.length === 16 ? `${value}:00` : value}Z`);
  if (Number.isNaN(wallClock.getTime())) return null;
  return new Date(wallClock.getTime() - clinicOffsetMs(wallClock)).toISOString();
}
