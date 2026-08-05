import React, { createContext, useContext, useState, useMemo, useEffect } from 'react';
import { ThemeProvider as MuiThemeProvider, createTheme } from '@mui/material/styles';
import CssBaseline from '@mui/material/CssBaseline';
import useMediaQuery from '@mui/material/useMediaQuery';

type ThemeMode = 'light' | 'dark';

interface ThemeContextType {
  mode: ThemeMode;
  toggleTheme: () => void;
}

const ThemeContext = createContext<ThemeContextType | undefined>(undefined);

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const prefersDarkMode = useMediaQuery('(prefers-color-scheme: dark)');
  const [mode, setMode] = useState<ThemeMode>(
    (localStorage.getItem('etop-theme') as ThemeMode) || (prefersDarkMode ? 'dark' : 'light')
  );

  useEffect(() => {
    localStorage.setItem('etop-theme', mode);
    document.documentElement.setAttribute('data-theme', mode);
  }, [mode]);

  const toggleTheme = () => {
    setMode((prevMode) => (prevMode === 'light' ? 'dark' : 'light'));
  };

  const theme = useMemo(
    () =>
      createTheme({
        palette: {
          mode,
          primary: {
            main: mode === 'dark' ? '#3b82f6' : '#2563eb',
            light: mode === 'dark' ? '#60a5fa' : '#60a5fa',
            dark: mode === 'dark' ? '#2563eb' : '#1d4ed8',
          },
          secondary: {
            main: mode === 'dark' ? '#a78bfa' : '#7c3aed',
            light: mode === 'dark' ? '#c4b5fd' : '#8b5cf6',
            dark: mode === 'dark' ? '#8b5cf6' : '#5b21b6',
          },
          success: {
            main: mode === 'dark' ? '#22c55e' : '#16a34a',
            contrastText: '#ffffff',
          },
          error: {
            main: mode === 'dark' ? '#ef4444' : '#dc2626',
            contrastText: '#ffffff',
          },
          warning: {
            main: mode === 'dark' ? '#eab308' : '#d97706',
            contrastText: '#ffffff',
          },
          info: {
            main: mode === 'dark' ? '#0ea5e9' : '#0284c7',
            contrastText: '#ffffff',
          },
          background: {
            default: mode === 'dark' ? '#0f172a' : '#f8fafc',
            paper: mode === 'dark' ? '#1e293b' : '#ffffff',
          },
          text: {
            primary: mode === 'dark' ? '#f8fafc' : '#0f172a',
            secondary: mode === 'dark' ? '#94a3b8' : '#475569',
          },
          divider: mode === 'dark' ? 'rgba(255,255,255,0.08)' : '#e2e8f0',
        },
        typography: {
          fontFamily: [
            '"Inter"',
            '-apple-system',
            'BlinkMacSystemFont',
            '"Segoe UI"',
            'Roboto',
            '"Helvetica Neue"',
            'Arial',
            'sans-serif',
          ].join(','),
        },
        shape: {
          borderRadius: 12,
        },
        components: {
          MuiButton: {
            styleOverrides: {
              root: {
                textTransform: 'none',
                fontWeight: 600,
                borderRadius: 10,
                transition: 'all 0.2s ease-in-out',
                '&:hover': {
                  transform: 'translateY(-1px)',
                },
                '&:active': {
                  transform: 'scale(0.98)',
                },
              },
            },
          },
          MuiCard: {
            styleOverrides: {
              root: {
                backgroundImage: 'none',
                borderRadius: 16,
                border: mode === 'dark' ? '1px solid rgba(255,255,255,0.08)' : '1px solid #e2e8f0',
                transition: 'all 0.2s ease-in-out',
                '&:hover': {
                  boxShadow: mode === 'dark'
                    ? '0 8px 32px rgba(0, 0, 0, 0.3)'
                    : '0 4px 20px rgba(15, 23, 42, 0.12)',
                },
              }
            }
          },
          MuiPaper: {
            styleOverrides: {
              root: {
                backgroundImage: 'none',
              },
            },
          },
          MuiChip: {
            styleOverrides: {
              root: {
                borderRadius: 8,
                fontWeight: 600,
              },
            },
          },
          MuiTab: {
            styleOverrides: {
              root: {
                textTransform: 'none',
                fontWeight: 500,
                minHeight: 44,
              },
            },
          },
        },
      }),
    [mode]
  );

  return (
    <ThemeContext.Provider value={{ mode, toggleTheme }}>
      <MuiThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </MuiThemeProvider>
    </ThemeContext.Provider>
  );
}

export function useThemeContext() {
  const context = useContext(ThemeContext);
  if (context === undefined) {
    throw new Error('useThemeContext must be used within a ThemeProvider');
  }
  return context;
}
