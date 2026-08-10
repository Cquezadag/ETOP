import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { RoleDto, PermissionDto } from '../api/types';
import { useTranslation } from 'react-i18next';
import { ConfirmModal } from '../components/ConfirmModal';

import {
  Box,
  Typography,
  Paper,
  List,
  ListItem,
  ListItemText,
  ListItemButton,
  Divider,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Switch,
  Alert,
  CircularProgress,
  Grid,
  Chip,
  IconButton,
  InputAdornment,
  FormGroup,
  FormControlLabel,
  alpha,
  useTheme,
} from '@mui/material';
import GlassCard from '../components/GlassCard';
import GlassModal from '../components/GlassModal';
import SearchIcon from '@mui/icons-material/Search';
import AddIcon from '@mui/icons-material/Add';
import SecurityIcon from '@mui/icons-material/Security';
import CheckCircleIcon from '@mui/icons-material/CheckCircle';

export default function RolesPage() {
  const { t } = useTranslation();
  const queryClient = useQueryClient();
  const [selectedRole, setSelectedRole] = useState<RoleDto | null>(null);
  const [searchRoles, setSearchRoles] = useState('');
  const [searchPerms, setSearchPerms] = useState('');
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [newRoleName, setNewRoleName] = useState('');
  const [newRoleDesc, setNewRoleDesc] = useState('');
  
  // Local state for permissions during edit
  const [editedPermissions, setEditedPermissions] = useState<string[]>([]);
  const [isEditing, setIsEditing] = useState(false);

  const { data: roles, isLoading: rolesLoading } = useQuery({
    queryKey: ['roles'],
    queryFn: api.getRoles
  });

  const { data: permissions, isLoading: permsLoading } = useQuery({
    queryKey: ['permissions'],
    queryFn: api.getPermissions
  });

  const createMutation = useMutation({
    mutationFn: api.createRole,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roles'] });
      setIsCreateOpen(false);
      setNewRoleName('');
      setNewRoleDesc('');
    }
  });

  const updatePermsMutation = useMutation({
    mutationFn: (data: { roleId: string, perms: string[] }) => api.updateRolePermissions(data.roleId, data.perms),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['roles'] });
      setIsEditing(false);
    }
  });

  const handleSelectRole = (role: RoleDto) => {
    setSelectedRole(role);
    setEditedPermissions(role.permissions || []);
    setIsEditing(false);
    setSearchPerms('');
  };

  const handleTogglePermission = (permName: string) => {
    setEditedPermissions(prev => 
      prev.includes(permName) ? prev.filter(p => p !== permName) : [...prev, permName]
    );
  };

  const handleSavePermissions = () => {
    if (selectedRole) {
      updatePermsMutation.mutate({ roleId: selectedRole.id, perms: editedPermissions });
    }
  };

  const filteredRoles = roles?.filter(r => r.name.toLowerCase().includes(searchRoles.toLowerCase())) || [];
  
  const filteredPerms = permissions?.filter(p => 
    p.name.toLowerCase().includes(searchPerms.toLowerCase()) || 
    (p.description && p.description.toLowerCase().includes(searchPerms.toLowerCase()))
  ) || [];

  return (
    <Box sx={{ px: { xs: 2, sm: 3 }, pb: 6 }}>
      {/* Header */}
      <Box sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' }, display: 'flex', alignItems: 'center', gap: 1 }}>
            <SecurityIcon color="primary" /> {t('nav.roles')}
          </Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>{t('roles.subtitle')}</Typography>
        </Box>
        <Button
          variant="contained"
          startIcon={<AddIcon />}
          onClick={() => setIsCreateOpen(true)}
          sx={{ borderRadius: 2, fontWeight: 700, px: 3, width: { xs: '100%', sm: 'auto' } }}
        >
          {t('roles.create')}
        </Button>
      </Box>

      <Grid container spacing={4}>
        {/* Roles List */}
        <Grid size={{ xs: 12, md: 4 }}>
          <GlassCard sx={{ height: { xs: 'auto', md: 'calc(100vh - 200px)' }, minHeight: { xs: 300, md: 'auto' }, display: 'flex', flexDirection: 'column' }}>
            <Box sx={{ p: 2, borderBottom: '1px solid', borderColor: 'divider' }}>
              <TextField
                variant="outlined"
                fullWidth
                size="small"
                placeholder={t('roles.search')}
                value={searchRoles}
                onChange={(e) => setSearchRoles(e.target.value)}
                slotProps={{
                  input: {
                    startAdornment: (
                      <InputAdornment position="start">
                        <SearchIcon fontSize="small" />
                      </InputAdornment>
                    ),
                  }
                }}
              />
            </Box>
            
            <Box sx={{ flexGrow: 1, overflow: 'auto' }}>
              {rolesLoading ? (
                <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}><CircularProgress /></Box>
              ) : filteredRoles.length === 0 ? (
                <Box sx={{ p: 4, textAlign: 'center', color: 'text.secondary' }}>
                  <Typography>{t('roles.noRoles')}</Typography>
                </Box>
              ) : (
                <List disablePadding>
                  {filteredRoles.map(role => (
                    <React.Fragment key={role.id}>
                      <ListItem disablePadding>
                        <ListItemButton
                          selected={selectedRole?.id === role.id}
                          onClick={() => handleSelectRole(role)}
                          sx={{ p: 2, '&.Mui-selected': { bgcolor: 'primary.main', color: 'primary.contrastText', '&:hover': { bgcolor: 'primary.dark' } } }}
                        >
                          <ListItemText 
                            primary={<Typography sx={{ fontWeight: 600 }}>{role.name}</Typography>}
                            secondary={
                              <Typography 
                                variant="body2" 
                                sx={{ color: selectedRole?.id === role.id ? 'rgba(255,255,255,0.7)' : 'text.secondary' }}
                              >
                                {`${role.permissions?.length || 0} ${t('roles.permissions').toLowerCase()}`}
                              </Typography>
                            }
                          />
                          {selectedRole?.id === role.id && <Chip label={t('users.active')} size="small" sx={{ bgcolor: 'rgba(255,255,255,0.2)', color: 'inherit', fontWeight: 700, fontSize: '0.65rem' }} />}
                        </ListItemButton>
                      </ListItem>
                      <Divider component="li" />
                    </React.Fragment>
                  ))}
                </List>
              )}
            </Box>
          </GlassCard>
        </Grid>

        {/* Permissions Panel */}
        <Grid size={{ xs: 12, md: 8 }}>
          <GlassCard sx={{ height: { xs: 'auto', md: 'calc(100vh - 200px)' }, minHeight: { xs: 300, md: 'auto' }, display: 'flex', flexDirection: 'column' }}>
            {!selectedRole ? (
              <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', height: '100%', color: 'text.secondary', py: 8 }}>
                <SecurityIcon sx={{ fontSize: 80, mb: 2, opacity: 0.15 }} />
                <Typography variant="h6" sx={{ fontWeight: 600, opacity: 0.5 }}>{t('roles.selectRole') || 'Select a role to view permissions'}</Typography>
              </Box>
            ) : (
              <>
                <Box sx={{ p: 3, borderBottom: '1px solid', borderColor: 'divider' }}>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Box>
                      <Typography variant="h5" sx={{ fontWeight: 800 }}>{selectedRole.name}</Typography>
                      <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                        {selectedRole.description || (t('roles.noDescription') || 'No description')}
                      </Typography>
                    </Box>
                    <Box>
                      {!isEditing ? (
                        <Button variant="outlined" onClick={() => setIsEditing(true)} sx={{ borderRadius: 2, fontWeight: 600 }}>
                          {t('roles.edit')} Permisos
                        </Button>
                      ) : (
                        <Box sx={{ display: 'flex', gap: 1 }}>
                          <Button variant="text" color="inherit" onClick={() => {
                            setIsEditing(false);
                            setEditedPermissions(selectedRole.permissions || []);
                          }}>
                            {t('roles.cancel')}
                          </Button>
                          <Button 
                            variant="contained" 
                            color="primary" 
                            onClick={handleSavePermissions}
                            disabled={updatePermsMutation.isPending}
                            startIcon={updatePermsMutation.isPending ? <CircularProgress size={16} /> : <CheckCircleIcon />}
                            sx={{ borderRadius: 2, fontWeight: 700 }}
                          >
                            {t('roles.save')}
                          </Button>
                        </Box>
                      )}
                    </Box>
                  </Box>
                </Box>

                <Box sx={{ p: 2, borderBottom: '1px solid', borderColor: 'divider' }}>
                  <TextField
                    variant="outlined"
                    fullWidth
                    size="small"
                    placeholder={t('roles.searchPermissions')}
                    value={searchPerms}
                    onChange={(e) => setSearchPerms(e.target.value)}
                    slotProps={{
                      input: {
                        startAdornment: (
                          <InputAdornment position="start">
                            <SearchIcon fontSize="small" />
                          </InputAdornment>
                        ),
                      }
                    }}
                  />
                </Box>

                <Box sx={{ flexGrow: 1, overflow: 'auto', p: 2 }}>
                  {permsLoading ? (
                    <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}><CircularProgress /></Box>
                  ) : (
                    <Grid container spacing={2}>
                      {filteredPerms.map((perm) => {
                        const hasPerm = editedPermissions.includes(perm.name);
                        return (
                          <Grid size={{ xs: 12, sm: 6, md: 6 }} key={perm.name}>
                            <Box 
                              sx={{ 
                                p: 2, 
                                border: '1px solid', 
                                borderRadius: 2,
                                borderColor: hasPerm ? 'primary.main' : 'divider',
                                background: hasPerm ? (theme: any) => alpha(theme.palette.primary.main, 0.08) : 'transparent',
                                transition: 'all 0.2s',
                                cursor: isEditing ? 'pointer' : 'default',
                                '&:hover': {
                                  borderColor: isEditing ? 'primary.main' : 'divider',
                                  background: isEditing ? (theme: any) => alpha(theme.palette.primary.main, 0.05) : 'transparent',
                                }
                              }}
                            >
                              <FormGroup>
                                <FormControlLabel
                                  control={
                                    <Switch
                                      checked={hasPerm}
                                      onChange={() => handleTogglePermission(perm.name)}
                                      disabled={!isEditing}
                                      color="primary"
                                    />
                                  }
                                  label={
                                    <Box>
                                      <Typography variant="body1" sx={{ fontWeight: hasPerm ? 700 : 400, color: hasPerm ? 'primary.main' : 'text.primary', fontSize: '0.85rem' }}>
                                        {perm.name}
                                      </Typography>
                                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.25 }}>
                                        {perm.description || (t('roles.noDescription') || 'No description')}
                                      </Typography>
                                    </Box>
                                  }
                                  sx={{ m: 0, alignItems: 'flex-start', '& .MuiFormControlLabel-label': { flexGrow: 1, ml: 1 } }}
                                />
                              </FormGroup>
                            </Box>
                          </Grid>
                        );
                      })}
                    </Grid>
                  )}
                </Box>
              </>
            )}
          </GlassCard>
        </Grid>
      </Grid>

      {/* Create Role Dialog */}
      <GlassModal open={isCreateOpen} onClose={() => setIsCreateOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>{t('roles.create')}</DialogTitle>
        <DialogContent>
          <Box sx={{ pt: 1, display: 'flex', flexDirection: 'column', gap: 2 }}>
            <TextField
              label={t('roles.name')}
              fullWidth
              value={newRoleName}
              onChange={(e) => setNewRoleName(e.target.value)}
              placeholder="e.g. Operator"
              autoFocus
            />
            <TextField
              label={t('roles.description')}
              fullWidth
              multiline
              rows={3}
              value={newRoleDesc}
              onChange={(e) => setNewRoleDesc(e.target.value)}
            />
          </Box>
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 3 }}>
          <Button onClick={() => setIsCreateOpen(false)} color="inherit">{t('roles.cancel')}</Button>
          <Button 
            variant="contained" 
            onClick={() => createMutation.mutate({ name: newRoleName, description: newRoleDesc })}
            disabled={!newRoleName.trim() || createMutation.isPending}
          >
            {createMutation.isPending ? <CircularProgress size={24} /> : t('roles.save')}
          </Button>
        </DialogActions>
      </GlassModal>

    </Box>
  );
}
