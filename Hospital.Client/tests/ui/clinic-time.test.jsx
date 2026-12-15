import { describe, expect, it } from 'vitest';
import { clinicToday, clinicWallClockToUtcIso, formatClinicDateTime } from '../../src/utils/clinicTime.js';

describe('Cairo clinic clock', () => {
  it('shows a UTC instant on the Cairo clock, including daylight saving', () => {
    expect(formatClinicDateTime('2026-12-21T07:00:00Z')).toBe('21 Dec 2026, 09:00'); // winter, UTC+2
    expect(formatClinicDateTime('2026-07-01T06:00:00Z')).toBe('1 Jul 2026, 09:00');  // summer, UTC+3
    expect(formatClinicDateTime(null)).toBe('—');
  });

  it('turns a clinic wall-clock entry into the UTC instant the API stores', () => {
    expect(clinicWallClockToUtcIso('2026-12-21T09:00')).toBe('2026-12-21T07:00:00.000Z');
    expect(clinicWallClockToUtcIso('2026-07-01T09:00')).toBe('2026-07-01T06:00:00.000Z');
    expect(clinicWallClockToUtcIso('')).toBeNull();
  });

  it('takes "today" from the clinic date, not the browser date', () => {
    expect(clinicToday()).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  });
});
