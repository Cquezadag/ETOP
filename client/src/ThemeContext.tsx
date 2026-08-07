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
            main: mode === 'dark' ? '#6366F1' : '#4F46E5', // Indigo
            light: mode === 'dark' ? '#818CF8' : '#6366F1',
            dark: mode === 'dark' ? '#4F46E5' : '#4338CA',
          },
          secondary: {
            main: mode === 'dark' ? '#10B981' : '#059669', // Emerald
            light: mode === 'dark' ? '#34D399' : '#10B981',
            dark: mode === 'dark' ? '#059669' : '#047857',
          },
          success: {
            main: mode === 'dark' ? '#22C55E' : '#16A34A',
            contrastText: '#ffffff',
          },
          error: {
            main: mode === 'dark' ? '#EF4444' : '#DC2626',
            contrastText: '#ffffff',
          },
          warning: {
            main: mode === 'dark' ? '#F59E0B' : '#D97706',
            contrastText: '#ffffff',
          },
          info: {
            main: mode === 'dark' ? '#3B82F6' : '#2563EB',
            contrastText: '#ffffff',
          },
          background: {
            default: mode === 'dark' ? '#0B0F19' : '#F3F4F6',
            paper: mode === 'dark' ? '#111827' : '#FFFFFF',
          },
          text: {
            primary: mode === 'dark' ? '#F9FAFB' : '#111827',
            secondary: mode === 'dark' ? '#9CA3AF' : '#6B7280',
          },
          divider: mode === 'dark' ? 'rgba(255,255,255,0.08)' : 'rgba(0,0,0,0.12)',
          action: {
            active: mode === 'dark' ? '#fff' : 'rgba(0, 0, 0, 0.54)',
            hover: mode === 'dark' ? 'rgba(255, 255, 255, 0.08)' : 'rgba(0, 0, 0, 0.04)',
            hoverOpacity: 0.08,
            selected: mode === 'dark' ? 'rgba(255, 255, 255, 0.16)' : 'rgba(0, 0, 0, 0.08)',
            selectedOpacity: 0.16,
            disabled: mode === 'dark' ? 'rgba(255, 255, 255, 0.3)' : 'rgba(0, 0, 0, 0.26)',
            disabledBackground: mode === 'dark' ? 'rgba(255, 255, 255, 0.12)' : 'rgba(0, 0, 0, 0.12)',
            disabledOpacity: 0.38,
            focus: mode === 'dark' ? 'rgba(255, 255, 255, 0.12)' : 'rgba(0, 0, 0, 0.12)',
            focusOpacity: 0.12,
            activatedOpacity: 0.24,
          },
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
          h1: { fontWeight: 800, letterSpacing: '-0.025em' },
          h2: { fontWeight: 800, letterSpacing: '-0.025em' },
          h3: { fontWeight: 700, letterSpacing: '-0.025em' },
          h4: { fontWeight: 700, letterSpacing: '-0.025em' },
          h5: { fontWeight: 600, letterSpacing: '-0.025em' },
          h6: { fontWeight: 600, letterSpacing: '-0.025em' },
          subtitle1: { fontWeight: 600, letterSpacing: '-0.015em' },
          subtitle2: { fontWeight: 600, letterSpacing: '-0.015em' },
          button: { textTransform: 'none', fontWeight: 600 },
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
                padding: '8px 16px',
                transition: 'all 0.2s cubic-bezier(0.4, 0, 0.2, 1)',
                '&:active': {
                  transform: 'scale(0.97)',
                },
              },
              contained: {
                boxShadow: mode === 'dark' 
                  ? 'inset 0 1px 1px rgba(255, 255, 255, 0.15), 0 2px 4px rgba(0,0,0,0.2)' 
                  : '0 1px 3px rgba(0,0,0,0.1), 0 1px 2px rgba(0,0,0,0.06)',
                '&:hover': {
                  boxShadow: mode === 'dark'
                    ? 'inset 0 1px 1px rgba(255, 255, 255, 0.2), 0 4px 6px rgba(0,0,0,0.3)'
                    : '0 4px 6px -1px rgba(0,0,0,0.1), 0 2px 4px -1px rgba(0,0,0,0.06)',
                }
              },
              outlined: {
                borderWidth: '1px',
                borderColor: mode === 'dark' ? 'rgba(255,255,255,0.15)' : 'rgba(0,0,0,0.15)',
                backgroundColor: mode === 'dark' ? 'rgba(255,255,255,0.02)' : '#ffffff',
                '&:hover': {
                  backgroundColor: mode === 'dark' ? 'rgba(255,255,255,0.05)' : 'rgba(0,0,0,0.02)',
                }
              }
            },
          },
          MuiCard: {
            styleOverrides: {
              root: {
                backgroundImage: 'none',
                borderRadius: 16,
                border: mode === 'dark' ? '1px solid rgba(255,255,255,0.08)' : '1px solid rgba(0,0,0,0.12)',
                backgroundColor: mode === 'dark' ? '#111827' : '#FFFFFF',
                boxShadow: mode === 'dark'
                  ? '0 4px 6px -1px rgba(0, 0, 0, 0.5), 0 2px 4px -1px rgba(0, 0, 0, 0.3)'
                  : '0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06)',
                transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              }
            }
          },
          MuiPaper: {
            styleOverrides: {
              root: {
                backgroundImage: 'none',
              },
              elevation1: {
                boxShadow: mode === 'dark'
                  ? '0 4px 6px -1px rgba(0, 0, 0, 0.5)'
                  : '0 4px 6px -1px rgba(0, 0, 0, 0.05)',
              }
            },
          },
          MuiChip: {
            styleOverrides: {
              root: {
                borderRadius: 8,
                fontWeight: 600,
                letterSpacing: '0.025em',
              },
            },
          },
          MuiTab: {
            styleOverrides: {
              root: {
                textTransform: 'none',
                fontWeight: 600,
                minHeight: 44,
                letterSpacing: '-0.01em',
              },
            },
          },
          MuiMenu: {
            styleOverrides: {
              paper: {
                borderRadius: 12,
                border: mode === 'dark' ? '1px solid rgba(255,255,255,0.1)' : '1px solid rgba(0,0,0,0.05)',
                boxShadow: mode === 'dark'
                  ? '0 10px 15px -3px rgba(0, 0, 0, 0.5), 0 4px 6px -2px rgba(0, 0, 0, 0.3)'
                  : '0 10px 15px -3px rgba(0, 0, 0, 0.1), 0 4px 6px -2px rgba(0, 0, 0, 0.05)',
              }
            }
          },
          MuiAppBar: {
            styleOverrides: {
              root: {
                backgroundImage: 'none',
              }
            }
          },
          MuiTableCell: {
            styleOverrides: {
              root: {
                padding: '10px 16px',
                fontSize: '0.875rem',
              },
              head: {
                fontWeight: 700,
                color: mode === 'dark' ? '#9CA3AF' : '#6B7280',
                backgroundColor: mode === 'dark' ? 'rgba(255,255,255,0.02)' : 'rgba(0,0,0,0.02)',
              }
            }
          },
          MuiCardContent: {
            styleOverrides: {
              root: {
                padding: '20px',
                '&:last-child': {
                  paddingBottom: '20px',
                }
              }
            }
          }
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
