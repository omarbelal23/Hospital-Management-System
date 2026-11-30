export function roleLandingPath(role) {
  const normalizedRole = String(role || '').trim().toLowerCase();
  if (normalizedRole === 'doctor') return '/dashboard';
  if (normalizedRole === 'admin') return '/admin/dashboard';
  if (normalizedRole === 'patient') return '/patient';
  return '/access-denied';
}

export function doctorRouteRedirect(role) {
  const normalizedRole = String(role || '').trim().toLowerCase();
  if (normalizedRole === 'doctor') return null;
  if (normalizedRole === 'admin') return '/admin/dashboard';
  if (normalizedRole === 'patient') return '/patient';
  return '/access-denied';
}
