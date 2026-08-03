import React from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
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

import DashboardIcon from '@mui/material/Icon'; // We'll use specific icons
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
import { useTranslation } from 'react-i18next';

export default function Layout() {
  const { user, logout, hasPermission } = useAuth();
  const { mode, toggleTheme } = useThemeContext();
  const navigate = useNavigate();
  const { t, i18n } = useTranslation();

  const [anchorElLang, setAnchorElLang] = React.useState<null | HTMLElement>(null);

  const handleOpenLangMenu = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorElLang(event.currentTarget);
  };

  const handleCloseLangMenu = () => {
    setAnchorElLang(null);
  };

  const changeLanguage = (lng: string) => {
    i18n.changeLanguage(lng);
    handleCloseLangMenu();
  };

  const navItems = [
    { to: '/', label: t('nav.dashboard'), icon: <SpeedIcon fontSize="small" />, permission: '' },
    { to: '/devices', label: t('nav.devices'), icon: <RouterIcon fontSize="small" />, permission: 'device:read' },
    { to: '/rules', label: t('nav.alertRules'), icon: <RuleIcon fontSize="small" />, permission: 'alarm:read' },
    { to: '/notifications', label: t('nav.notifications'), icon: <NotificationsIcon fontSize="small" />, permission: 'alarm:read' },
    { to: '/users', label: t('nav.users'), icon: <GroupIcon fontSize="small" />, permission: 'user:read' },
    { to: '/roles', label: t('nav.roles', 'Roles'), icon: <SecurityIcon fontSize="small" />, permission: 'role:read' },
  ];

  const visibleNavItems = navItems.filter(item => !item.permission || hasPermission(item.permission));

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', minHeight: '100vh' }}>
      <AppBar position="sticky" color="default" elevation={1} sx={{ backgroundColor: 'background.paper' }}>
        <Container maxWidth="xl">
          <Toolbar disableGutters sx={{ justifyContent: 'space-between' }}>
            {/* Logo Section */}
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

            {/* Navigation Links */}
            <Box sx={{ display: { xs: 'none', md: 'flex' }, gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
              {visibleNavItems.map((item) => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.to === '/'}
                  style={{ textDecoration: 'none' }}
                >
                  {({ isActive }) => (
                    <Button
                      variant={isActive ? 'contained' : 'text'}
                      color={isActive ? 'primary' : 'inherit'}
                      startIcon={item.icon}
                      disableElevation
                      size="small"
                      sx={{
                        px: 1.5,
                        borderRadius: 2,
                        color: isActive ? 'primary.contrastText' : 'text.secondary',
                        backgroundColor: isActive ? 'primary.main' : 'transparent',
                        '&:hover': {
                          backgroundColor: isActive ? 'primary.dark' : 'action.hover',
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
            <Box sx={{ display: 'flex', alignItems: 'center', gap: { xs: 1, sm: 2 } }}>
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
                <IconButton onClick={toggleTheme} color="inherit">
                  {mode === 'light' ? <DarkModeIcon /> : <LightModeIcon />}
                </IconButton>
              </Tooltip>

              <Box sx={{ display: 'flex', alignItems: 'center', borderLeft: 1, borderColor: 'divider', pl: 2 }}>
                <Box sx={{ display: { xs: 'none', sm: 'flex' }, flexDirection: 'column', alignItems: 'flex-end', mr: 2 }}>
                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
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

      <Box component="main" sx={{ flexGrow: 1, p: 3, backgroundColor: 'background.default' }}>
        <Container maxWidth="xl" disableGutters>
          <Outlet />
        </Container>
      </Box>
    </Box>
  );
}
