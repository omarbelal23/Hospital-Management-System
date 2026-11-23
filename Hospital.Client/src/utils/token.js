export function readToken(token) {
  try {
    const raw = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const encoded = raw.padEnd(Math.ceil(raw.length / 4) * 4, '=');
    const claims = JSON.parse(decodeURIComponent(
      Array.from(atob(encoded), (char) => `%${char.charCodeAt(0).toString(16).padStart(2, '0')}`).join(''),
    ));
    const role = claims.role || claims.roles || claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'];
    return {
      name: claims.unique_name || claims.name || claims['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] || 'Staff member',
      role: Array.isArray(role) ? role[0] : role || 'Unknown',
      expiresAt: claims.exp ? claims.exp * 1000 : null,
    };
  } catch {
    return null;
  }
}
