import { createContext, useContext, useState, type ReactNode } from 'react';
import { api, getAuth, setAuth, type StoredAuth } from '../api/client';
import type { AuthResponse } from '../types';

interface AuthContextValue {
  user: StoredAuth | null;
  isAdmin: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, fullName: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

function toStored(r: AuthResponse): StoredAuth {
  return {
    accessToken: r.accessToken,
    refreshToken: r.refreshToken,
    userId: r.userId,
    email: r.email,
    fullName: r.fullName,
    role: r.role,
  };
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<StoredAuth | null>(getAuth());

  const persist = (r: AuthResponse) => {
    const stored = toStored(r);
    setAuth(stored);
    setUser(stored);
  };

  const login = async (email: string, password: string) => {
    const r = await api<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    });
    persist(r);
  };

  const register = async (email: string, fullName: string, password: string) => {
    const r = await api<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ email, fullName, password }),
    });
    persist(r);
  };

  const logout = () => {
    setAuth(null);
    setUser(null);
  };

  return (
    <AuthContext.Provider value={{ user, isAdmin: user?.role === 'Admin', login, register, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
