import React from 'react';
import { NavLink, Outlet, useNavigate, useLocation } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { useThemeContext } from '../ThemeContext';

import AppBar from '@mui/material/AppBar';
import Box from '@mui/material/Box';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import Button from '@mui/material/Button';
import IconButton from '@mui/material/IconButton';
import Avatar from '@mui/material/Avatar';
import Tooltip from '@mui/material/Tooltip';
import Container from '@mui/material/Container';
import Chip from '@mui/material/Chip';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import Drawer from '@mui/material/Drawer';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemButton from '@mui/material/ListItemButton';
import ListItemIcon from '@mui/material/ListItemIcon';
import ListItemText from '@mui/material/ListItemText';
import Divider from '@mui/material/Divider';

import MenuIcon from '@mui/icons-material/Menu';
import SpeedIcon from '@mui/icons-material/Speed';
import RouterIcon from '@mui/icons-material/Router';
import RuleIcon from '@mui/icons-material/Rule';
import NotificationsIcon from '@mui/icons-material/Notifications';
import GroupIcon from '@mui/icons-material/Group';
import SecurityIcon from '@mui/icons-material/Security';
import DarkModeIcon from '@mui/icons-material/DarkMode';
import LightModeIcon from '@mui/icons-material/LightMode';
import LogoutIcon from '@mui/icons-material/Logout';
import PublicIcon from '@mui/icons-material/Public';
import SettingsIcon from '@mui/icons-material/Settings';
import { useTranslation } from 'react-i18next';

const DRAWER_WIDTH = 240;

export default function Layout() {
  const { user, logout, hasPermission } = useAuth();
  const { mode, toggleTheme } = useThemeContext();
  const navigate = useNavigate();
  const location = useLocation();
  const { t, i18n } = useTranslation();

  const [mobileOpen, setMobileOpen] = React.useState(false);
  const [anchorElLang, setAnchorElLang] = React.useState<null | HTMLElement>(null);

  const handleOpenLangMenu = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorElLang(event.currentTarget);
  };

  const handleCloseLangMenu = () => {
    setAnchorElLang(null);
  };

  const changeLanguage = async (lng: string) => {
    i18n.changeLanguage(lng);
    localStorage.setItem('etop-language', lng);
    handleCloseLangMenu();

    if (user) {
      try {
        const token = localStorage.getItem('etop_token');
        await fetch('/api/users/preferences', {
          method: 'PUT',
          headers: { 
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`
          },
          body: JSON.stringify({ language: lng, theme: mode })
        });
      } catch (err) {
        console.error('Failed to save language preference', err);
      }
    }
  };

  const navItems = [
    { to: '/', label: t('nav.dashboard'), permission: '' },
    { to: '/devices', label: t('nav.devices'), permission: 'device:read' },
    { to: '/rules', label: t('nav.alertRules'), permission: 'alarm:read' },
    { to: '/notifications', label: t('nav.notifications'), permission: 'alarm:read' },
    { to: '/reports', label: t('nav.reports', 'Reports'), permission: 'device:read' },
    { to: '/users', label: t('nav.users'), permission: 'user:read' },
    { to: '/roles', label: t('nav.roles', 'Roles'), permission: 'role:read' },
  ];

  const visibleNavItems = navItems.filter(item => !item.permission || hasPermission(item.permission));

  const handleToggleTheme = async () => {
    toggleTheme(); // updates context and localStorage
    if (user) {
      try {
        const token = localStorage.getItem('etop_token');
        const newMode = mode === 'light' ? 'dark' : 'light';
        await fetch('/api/users/preferences', {
          method: 'PUT',
          headers: { 
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${token}`
          },
          body: JSON.stringify({ language: i18n.language, theme: newMode })
        });
      } catch (err) {
        console.error('Failed to save theme preference', err);
      }
    }
  };

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const drawerContent = (
    <Box sx={{ width: DRAWER_WIDTH, pt: 1 }}>
      <Box sx={{ px: 2, py: 2, display: 'flex', alignItems: 'center', gap: 1.5 }}>
        <Avatar
          variant="rounded"
          sx={{
            bgcolor: 'primary.main',
            width: 40,
            height: 40,
            fontWeight: 700,
            background: 'linear-gradient(135deg, #1976d2, #9c27b0)',
          }}
        >
          E
        </Avatar>
        <Box>
          <Typography variant="h6" sx={{ fontWeight: 700, lineHeight: 1.2, fontSize: '1.1rem' }}>
            ETOP
          </Typography>
          <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600, letterSpacing: 1 }}>
            V0.8.0
          </Typography>
        </Box>
      </Box>
      <Divider sx={{ mx: 2 }} />
      <List sx={{ px: 1, pt: 1 }}>
        {visibleNavItems.map((item) => {
          const isActive = item.to === '/' ? location.pathname === '/' : location.pathname.startsWith(item.to);
          return (
            <ListItem key={item.to} disablePadding sx={{ mb: 0.5 }}>
              <ListItemButton
                selected={isActive}
                onClick={() => { navigate(item.to); setMobileOpen(false); }}
                sx={{
                  borderRadius: 2,
                  mb: 0.25,
                  py: 1,
                  '&.Mui-selected': {
                    backgroundColor: 'rgba(99, 102, 241, 0.1)',
                    color: 'primary.main',
                    borderLeft: '3px solid',
                    borderColor: 'primary.main',
                    '&:hover': { backgroundColor: 'rgba(99, 102, 241, 0.15)' },
                  },
                  '&:hover': { backgroundColor: 'rgba(0, 0, 0, 0.04)' },
                }}
              >
                <ListItemText primary={item.label} sx={{ '& .MuiListItemText-primary': { fontSize: '0.875rem', fontWeight: isActive ? 600 : 500 } }} />
              </ListItemButton>
            </ListItem>
          );
        })}
      </List>
      <Divider sx={{ mx: 2, mt: 1 }} />
      <List sx={{ px: 1, pt: 1 }}>
        <ListItem disablePadding>
          <ListItemButton onClick={() => { navigate('/settings'); setMobileOpen(false); }} sx={{ borderRadius: 2 }}>
            <ListItemText primary={t('nav.settings', 'Settings')} sx={{ '& .MuiListItemText-primary': { fontSize: '0.9rem' } }} />
          </ListItemButton>
        </ListItem>
        <ListItem sx={{ display: 'flex', gap: 2, py: 1, justifyContent: 'center' }}>
          <IconButton onClick={handleToggleTheme} color="inherit" sx={{ border: '1px solid', borderColor: 'divider' }}>
            {mode === 'light' ? <DarkModeIcon /> : <LightModeIcon />}
          </IconButton>
          <IconButton onClick={(e) => { handleOpenLangMenu(e); }} color="inherit" sx={{ border: '1px solid', borderColor: 'divider' }}>
            <PublicIcon />
          </IconButton>
        </ListItem>
        <ListItem disablePadding>
          <ListItemButton onClick={() => { handleLogout(); setMobileOpen(false); }} sx={{ borderRadius: 2, color: 'error.main' }}>
            <ListItemText primary={t('nav.signOut')} sx={{ '& .MuiListItemText-primary': { fontSize: '0.9rem' } }} />
          </ListItemButton>
        </ListItem>
      </List>
      {user && (
        <>
          <Divider sx={{ mx: 2, mt: 1 }} />
          <Box sx={{ px: 3, py: 2 }}>
            <Typography variant="body2" sx={{ fontWeight: 600, fontSize: '0.85rem' }}>
              {user.email}
            </Typography>
            <Box sx={{ display: 'flex', gap: 0.5, mt: 0.5, flexWrap: 'wrap' }}>
              {user.roles?.map((r) => (
                <Chip
                  key={r}
                  label={r}
                  size="small"
                  color={r === 'Admin' ? 'error' : 'default'}
                  variant={r === 'Admin' ? 'filled' : 'outlined'}
                  sx={{ height: 20, fontSize: '0.65rem', fontWeight: 600 }}
                />
              ))}
            </Box>
          </Box>
        </>
      )}
    </Box>
  );

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', minHeight: '100dvh' }}>
      <AppBar position="sticky" elevation={0} sx={{ 
        background: mode === 'dark' ? 'rgba(11, 15, 25, 0.7)' : 'rgba(249, 250, 251, 0.8)', 
        backdropFilter: 'blur(20px) saturate(180%)', 
        borderBottom: '1px solid', 
        borderColor: 'divider', 
        boxShadow: 'none',
        color: 'text.primary'
      }}>
        <Container maxWidth="xl" disableGutters>
          <Toolbar disableGutters sx={{ justifyContent: 'space-between', px: { xs: 1.5, sm: 3 } }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <IconButton
                color="inherit"
                edge="start"
                onClick={() => setMobileOpen(!mobileOpen)}
                sx={{ display: { md: 'none' }, mr: 0.5 }}
              >
                <MenuIcon />
              </IconButton>
              <Box sx={{ display: 'flex', alignItems: 'center', cursor: 'pointer' }} onClick={() => navigate('/')}>
                <Avatar
                  variant="rounded"
                  sx={{
                    bgcolor: 'primary.main',
                    width: 36,
                    height: 36,
                    mr: 1.5,
                    fontWeight: 700,
                    background: 'linear-gradient(135deg, #1976d2, #9c27b0)',
                  }}
                >
                  E
                </Avatar>
                <Box>
                  <Typography variant="h6" noWrap component="div" sx={{ fontWeight: 700, lineHeight: 1.2 }}>
                    ETOP
                  </Typography>
                  <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600, letterSpacing: 1 }}>
                    V0.8.0
                  </Typography>
                </Box>
              </Box>
            </Box>

            {/* Desktop Navigation Links */}
            <Box sx={{ display: { xs: 'none', md: 'flex' }, gap: 0.75, alignItems: 'center' }}>
              {visibleNavItems.map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.to === '/'}
                  style={{ textDecoration: 'none' }}
                >
                  {({ isActive }) => (
                    <Button
                      variant="text"
                      color={isActive ? 'primary' : 'inherit'}
                      disableElevation
                      size="small"
                      sx={{
                        px: 2,
                        py: 0.75,
                        borderRadius: 2,
                        fontSize: '0.85rem',
                        fontWeight: isActive ? 600 : 500,
                        color: isActive ? 'primary.main' : 'text.secondary',
                        backgroundColor: isActive ? 'rgba(99, 102, 241, 0.1)' : 'transparent',
                        '&:hover': {
                          backgroundColor: isActive ? 'rgba(99, 102, 241, 0.15)' : 'action.hover',
                        },
                      }}
                    >
                      {item.label}
                    </Button>
                  )}
                </NavLink>
              ))}
            </Box>

            {/* Actions Section */}
            <Box sx={{ display: 'flex', alignItems: 'center', gap: { xs: 0.5, sm: 1.5 } }}>
              <Tooltip title={t('nav.switchLanguage', 'Switch Language')}>
                <Button onClick={handleOpenLangMenu} color="inherit" startIcon={<PublicIcon />} sx={{ minWidth: 0, px: 1, display: { xs: 'none', sm: 'flex' } }}>
                  {i18n.language.substring(0, 2).toUpperCase()}
                </Button>
              </Tooltip>
              <Menu
                anchorEl={anchorElLang}
                open={Boolean(anchorElLang)}
                onClose={handleCloseLangMenu}
              >
                <MenuItem onClick={() => changeLanguage('en')}>English (EN)</MenuItem>
                <MenuItem onClick={() => changeLanguage('es')}>Español (ES)</MenuItem>
                <MenuItem onClick={() => changeLanguage('fr')}>Français (FR)</MenuItem>
                <MenuItem onClick={() => changeLanguage('it')}>Italiano (IT)</MenuItem>
                <MenuItem onClick={() => changeLanguage('id')}>Bahasa Indonesia (ID)</MenuItem>
              </Menu>

              <Tooltip title={`Switch to ${mode === 'light' ? 'dark' : 'light'} mode`}>
                <IconButton onClick={handleToggleTheme} color="inherit" size="small">
                  {mode === 'light' ? <DarkModeIcon /> : <LightModeIcon />}
                </IconButton>
              </Tooltip>

              <Tooltip title={t('nav.settings', 'Settings')}>
                <IconButton onClick={() => navigate('/settings')} color="inherit" size="small" sx={{ border: '1px solid', borderColor: 'divider' }}>
                  <SettingsIcon fontSize="small" />
                </IconButton>
              </Tooltip>

              <Box sx={{ display: 'flex', alignItems: 'center', borderLeft: { sm: 1 }, borderColor: 'divider', pl: { sm: 1.5 } }}>
                <Box sx={{ display: { xs: 'none', sm: 'flex' }, flexDirection: 'column', alignItems: 'flex-end', mr: 1.5 }}>
                  <Typography variant="body2" sx={{ fontWeight: 600, fontSize: '0.8rem' }}>
                    {user?.email}
                  </Typography>
                  <Box sx={{ display: 'flex', gap: 0.5, mt: 0.5 }}>
                    {user?.roles?.map((r) => (
                      <Chip
                        key={r}
                        label={r}
                        size="small"
                        color={r === 'Admin' ? 'error' : 'default'}
                        variant={r === 'Admin' ? 'filled' : 'outlined'}
                        sx={{ height: 20, fontSize: '0.65rem', fontWeight: 600 }}
                      />
                    ))}
                  </Box>
                </Box>
                <Tooltip title={t('nav.signOut')}>
                  <IconButton onClick={handleLogout} color="error" size="small" sx={{ border: 1, borderColor: 'error.main' }}>
                    <LogoutIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              </Box>
            </Box>
          </Toolbar>
        </Container>
      </AppBar>

      {/* Mobile Drawer */}
      <Drawer
        variant="temporary"
        open={mobileOpen}
        onClose={() => setMobileOpen(false)}
        ModalProps={{ keepMounted: true }}
        sx={{
          display: { xs: 'block', md: 'none' },
          '& .MuiDrawer-paper': { boxSizing: 'border-box', width: DRAWER_WIDTH, backgroundColor: 'background.paper', backgroundImage: 'none' },
        }}
      >
        {drawerContent}
      </Drawer>

      <Box component="main" sx={{ flexGrow: 1, p: { xs: 0.5, sm: 3 }, backgroundColor: 'background.default' }}>
        <Container maxWidth="xl" disableGutters>
          <Outlet />
        </Container>
        
        <Box component="footer" sx={{ mt: 4, py: 2, textAlign: 'center', borderTop: '1px solid', borderColor: 'divider' }}>
          <Typography variant="caption" color="text.secondary" sx={{ opacity: 0.8 }}>
            By Cia Telredsat Sac. <a href="https://www.telredsat.com" target="_blank" rel="noopener noreferrer" style={{ color: 'inherit' }}>www.telredsat.com</a>
          </Typography>
        </Box>
      </Box>
    </Box>
  );
}
