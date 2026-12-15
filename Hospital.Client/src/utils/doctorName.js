// Doctor names are stored by administrators and often already carry the title
// ("Dr. Salma Hassan"). The UI adds the title itself, so a shared helper keeps
// it from being printed twice wherever a doctor is named.
const TITLE_PREFIX = /^\s*dr\.?\s+/i;

export function withoutDoctorTitle(name) {
  return String(name || '').replace(TITLE_PREFIX, '').trim();
}

export function doctorName(name, fallback = 'Care team') {
  const plain = withoutDoctorTitle(name);
  return plain ? `Dr. ${plain}` : fallback;
}

// Free text that already names a doctor (notification copy, notes) can arrive
// with the title twice; collapse it so the sentence reads normally.
export function cleanDoctorMentions(text) {
  return String(text ?? '').replace(/\bdr\.?\s+dr\.?\s+/gi, 'Dr. ');
}
