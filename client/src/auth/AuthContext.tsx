import React, { createContext, useContext, useState, useEffect, ReactNode } from 'react';

interface AuthState {
  token: string | null;
  user: { id: string; email: string; displayName: string; tenantId: string; roles: string[]; permissions: string[] } | null;
  isAuthenticated: boolean;
  hasPermission: (permission: string) => boolean;
  hasRole: (role: string) => boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthState | null>(null);

const API_BASE = '/api';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('etop_token'));
  const [user, setUser] = useState<{ id: string; email: string; displayName: string; tenantId: string; roles: string[]; permissions: string[] } | null>(null);

  useEffect(() => {
    if (token) {
      try {
        const payload = JSON.parse(atob(token.split('.')[1]));
        const roles: string[] = [];
        const permissions: string[] = [];

        const roleClaimKey = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
        const rawRole = payload.role || payload[roleClaimKey];
        if (Array.isArray(rawRole)) {
          roles.push(...rawRole);
        } else if (typeof rawRole === 'string') {
          roles.push(rawRole);
        }

        const rawPermission = payload.permission;
        if (Array.isArray(rawPermission)) {
          permissions.push(...rawPermission);
        } else if (typeof rawPermission === 'string') {
          permissions.push(rawPermission);
        }

        setUser({
          id: payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || payload.sub || payload.id || '',
          email: payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] || payload.email || '',
          displayName: payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name'] || payload.name || payload.email || 'User',
          tenantId: payload.tenant_id || payload.tenantId || '00000000-0000-0000-0000-000000000000',
          roles,
          permissions,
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

    if (data.user) {
      if (data.user.language) {
        localStorage.setItem('etop-language', data.user.language);
      }
      if (data.user.theme) {
        localStorage.setItem('etop-theme', data.user.theme);
      }
      // Force reload to apply new language/theme immediately if they changed
      // or we can just set them and let the app handle it.
      // E.g., window.dispatchEvent(new Event('preferences_changed'));
    }

    localStorage.setItem('etop_token', accessToken);
    setToken(accessToken);
  };

  const logout = () => {
    localStorage.removeItem('etop_token');
    localStorage.removeItem('etop-language');
    localStorage.removeItem('etop-theme');
    setToken(null);
    setUser(null);
  };

  const hasPermission = (permission: string): boolean => {
    if (!user) return false;
    if (user.permissions.includes('platform:admin')) return true;
    return user.permissions.includes(permission);
  };

  const hasRole = (role: string): boolean => {
    if (!user) return false;
    return user.roles.includes(role);
  };

  return (
    <AuthContext.Provider value={{ token, user, isAuthenticated: !!token, hasPermission, hasRole, login, logout }}>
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
