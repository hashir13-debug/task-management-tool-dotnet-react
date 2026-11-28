import { createContext, useContext, useState, useCallback, useMemo } from 'react';
import { authService } from '../services/authService';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(() => localStorage.getItem('taskflow_token'));
  const [user, setUser] = useState(() => {
    const saved = localStorage.getItem('taskflow_user');
    return saved ? JSON.parse(saved) : null;
  });

  const persistSession = useCallback((authResponse) => {
    localStorage.setItem('taskflow_token', authResponse.token);
    localStorage.setItem('taskflow_user', JSON.stringify(authResponse.user));
    setToken(authResponse.token);
    setUser(authResponse.user);
  }, []);

  const login = useCallback(
    async (credentials) => {
      const response = await authService.login(credentials);
      persistSession(response);
      return response;
    },
    [persistSession]
  );

  const register = useCallback(
    async (payload) => {
      const response = await authService.register(payload);
      persistSession(response);
      return response;
    },
    [persistSession]
  );

  const logout = useCallback(() => {
    localStorage.removeItem('taskflow_token');
    localStorage.removeItem('taskflow_user');
    setToken(null);
    setUser(null);
  }, []);

  const refreshProfile = useCallback(async () => {
    const profile = await authService.getProfile();
    localStorage.setItem('taskflow_user', JSON.stringify(profile));
    setUser(profile);
    return profile;
  }, []);

  const value = useMemo(
    () => ({
      token,
      user,
      isAuthenticated: Boolean(token),
      isAdmin: user?.role === 'Admin',
      login,
      register,
      logout,
      refreshProfile,
    }),
    [token, user, login, register, logout, refreshProfile]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return ctx;
}
