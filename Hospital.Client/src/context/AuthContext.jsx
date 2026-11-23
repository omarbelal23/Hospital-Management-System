import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { TOKEN_KEY } from '../services/http.js';
import { readToken } from '../utils/token.js';

const AuthContext = createContext(null);

function getSession() {
  const token = sessionStorage.getItem(TOKEN_KEY);
  if (!token) return null;
  const user = readToken(token);
  if (!user || (user.expiresAt && user.expiresAt <= Date.now())) {
    sessionStorage.removeItem(TOKEN_KEY);
    return null;
  }
  return { token, user };
}

export function AuthProvider({ children }) {
  const [session, setSession] = useState(getSession);
  const signOut = useCallback(() => {
    sessionStorage.removeItem(TOKEN_KEY);
    setSession(null);
  }, []);

  useEffect(() => {
    window.addEventListener('hospital:unauthorized', signOut);
    return () => window.removeEventListener('hospital:unauthorized', signOut);
  }, [signOut]);

  const signIn = useCallback((token) => {
    const user = readToken(token);
    if (!user) throw new Error('The API returned an unreadable access token.');
    if (user.expiresAt && user.expiresAt <= Date.now()) throw new Error('The API returned an expired access token.');
    sessionStorage.setItem(TOKEN_KEY, token);
    setSession({ token, user });
    return user;
  }, []);

  const value = useMemo(() => ({
    token: session?.token || null,
    user: session?.user || null,
    isAuthenticated: Boolean(session),
    isDoctor: session?.user?.role?.toLowerCase() === 'doctor',
    isPatient: session?.user?.role?.toLowerCase() === 'patient',
    signIn,
    signOut,
  }), [session, signIn, signOut]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  return useContext(AuthContext);
}
