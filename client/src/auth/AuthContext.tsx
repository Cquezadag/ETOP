import React, { createContext, useContext, useState, useEffect, ReactNode } from 'react';

interface AuthState {
  token: string | null;
  user: { email: string; displayName: string; tenantId: string } | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthState | null>(null);

const API_BASE = '/api';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('etop_token'));
  const [user, setUser] = useState<{ email: string; displayName: string; tenantId: string } | null>(null);

  useEffect(() => {
    if (token) {
      try {
        const payload = JSON.parse(atob(token.split('.')[1]));
        setUser({
          email: payload.email || '',
          displayName: payload.name || payload.email || 'User',
          tenantId: payload.tenant_id || payload.tenantId || '00000000-0000-0000-0000-000000000000',
        });
      } catch {
        setToken(null);
        localStorage.removeItem('etop_token');
      }
    }
  }, [token]);

  const login = async (email: string, password: string) => {
    const response = await fetch(`${API_BASE}/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    });

    if (!response.ok) {
      throw new Error('Invalid credentials');
    }

    const data = await response.json();
    const accessToken = data.token || data.accessToken || data.Token;
    if (!accessToken) {
      throw new Error('No token received');
    }

    localStorage.setItem('etop_token', accessToken);
    setToken(accessToken);
  };

  const logout = () => {
    localStorage.removeItem('etop_token');
    setToken(null);
    setUser(null);
  };

  return (
    <AuthContext.Provider value={{ token, user, isAuthenticated: !!token, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
