import React, { createContext, useContext, useState } from 'react';
import { clinicApi } from '../api/clinicApi';
import { loadStoredSession, saveStoredSession } from '../api/http';
import type { AuthenticatedUser, AuthResponse, ClinicRole } from '../types/api';

interface AuthContextValue {
  user: AuthenticatedUser | null;
  isAuthenticated: boolean;
  login: (emailOrUserName: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  hasRole: (...roles: ClinicRole[]) => boolean;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [session, setSession] = useState<AuthResponse | null>(() => loadStoredSession());

  const login = async (emailOrUserName: string, password: string) => {
    const auth = await clinicApi.login(emailOrUserName, password);
    saveStoredSession(auth);
    setSession(auth);
  };

  const logout = async () => {
    try {
      if (session?.refreshToken) {
        await clinicApi.logout(session.refreshToken);
      }
    } finally {
      saveStoredSession(null);
      setSession(null);
    }
  };

  const hasRole = (...roles: ClinicRole[]) =>
    Boolean(session?.user && roles.includes(session.user.role));

  return (
    <AuthContext.Provider value={{ user: session?.user ?? null, isAuthenticated: Boolean(session?.accessToken), login, logout, hasRole }}>
      {children}
    </AuthContext.Provider>
  );
};

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return ctx;
}
