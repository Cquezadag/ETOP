import React from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

const navItems = [
  { to: '/', label: 'Dashboard', icon: 'D' },
  { to: '/devices', label: 'Devices', icon: 'M' },
  { to: '/rules', label: 'Alert Rules', icon: 'R' },
  { to: '/notifications', label: 'Notifications', icon: 'N' },
];

export default function Layout() {
  const { user, logout } = useAuth();

  return (
    <div style={{
      minHeight: '100vh',
      background: '#0d0d1a',
      color: '#e0e0ff',
      fontFamily: '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif',
      display: 'flex',
    }}>
      <aside style={{
        width: 220,
        background: '#12122a',
        borderRight: '1px solid #2a2a4a',
        display: 'flex',
        flexDirection: 'column',
        padding: '20px 0',
        flexShrink: 0,
      }}>
        <div style={{ padding: '0 20px 20px', borderBottom: '1px solid #2a2a4a' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <div style={{
              width: 32, height: 32, borderRadius: 8,
              background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
              display: 'flex', alignItems: 'center', justifyContent: 'center',
              fontWeight: 700, fontSize: 14, color: '#fff',
            }}>E</div>
            <div>
              <div style={{ fontSize: 15, fontWeight: 700, color: '#e0e0ff' }}>ETOP</div>
              <div style={{ fontSize: 10, color: '#8888aa' }}>v0.8.0</div>
            </div>
          </div>
        </div>

        <nav style={{ flex: 1, padding: '12px 0' }}>
          {navItems.map(item => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              style={({ isActive }) => ({
                display: 'flex',
                alignItems: 'center',
                gap: 10,
                padding: '10px 20px',
                color: isActive ? '#e0e0ff' : '#8888aa',
                background: isActive ? '#1a1a3a' : 'transparent',
                textDecoration: 'none',
                fontSize: 14,
                borderRight: isActive ? '3px solid #60a5fa' : '3px solid transparent',
                transition: 'all 0.15s',
              })}
            >
              <span style={{
                width: 24, height: 24, borderRadius: 6,
                background: '#1a1a3a',
                display: 'flex', alignItems: 'center', justifyContent: 'center',
                fontSize: 12, fontWeight: 600,
              }}>{item.icon}</span>
              {item.label}
            </NavLink>
          ))}
        </nav>

        <div style={{ padding: '16px 20px', borderTop: '1px solid #2a2a4a' }}>
          <div style={{ fontSize: 12, color: '#8888aa', marginBottom: 8 }}>{user?.email}</div>
          <button onClick={logout} style={{
            width: '100%', padding: '8px 0', borderRadius: 6,
            background: '#1a1a3a', border: '1px solid #2a2a4a',
            color: '#8888aa', fontSize: 12, cursor: 'pointer',
          }}>Sign Out</button>
        </div>
      </aside>

      <main style={{ flex: 1, overflow: 'auto' }}>
        <Outlet />
      </main>
    </div>
  );
}
