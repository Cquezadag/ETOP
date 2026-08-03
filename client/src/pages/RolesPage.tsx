import React, { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { RoleDto, PermissionDto } from '../api/types';
import { useTranslation } from 'react-i18next';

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
  FormControlLabel
} from '@mui/material';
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
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 4 }}>
        <Typography variant="h4" sx={{ fontWeight: 'bold', display: 'flex', alignItems: 'center', gap: 1 }}>
          <SecurityIcon fontSize="large" color="primary" />
          {t('roles.title')}
        </Typography>
        <Button 
          variant="contained" 
          startIcon={<AddIcon />} 
          onClick={() => setIsCreateOpen(true)}
          sx={{ borderRadius: 2, px: 3 }}
        >
          {t('roles.create')}
        </Button>
      </Box>

      <Grid container spacing={4}>
        {/* Roles List */}
        <Grid size={{ xs: 12, md: 4 }}>
          <Paper elevation={0} sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 3, height: 'calc(100vh - 180px)', display: 'flex', flexDirection: 'column' }}>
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
                          sx={{ p: 2, '&.Mui-selected': { bgcolor: 'primary.light', color: 'primary.contrastText', '&:hover': { bgcolor: 'primary.main' } } }}
                        >
                          <ListItemText 
                            primary={<Typography sx={{ fontWeight: 600 }}>{role.name}</Typography>}
                            secondary={
                              <Typography 
                                variant="body2" 
                                sx={{ color: selectedRole?.id === role.id ? 'inherit' : 'text.secondary', opacity: 0.8 }}
                              >
                                {`${role.permissions?.length || 0} ${t('roles.permissions').toLowerCase()}`}
                              </Typography>
                            }
                          />
                        </ListItemButton>
                      </ListItem>
                      <Divider component="li" />
                    </React.Fragment>
                  ))}
                </List>
              )}
            </Box>
          </Paper>
        </Grid>

        {/* Permissions Panel */}
        <Grid size={{ xs: 12, md: 8 }}>
          <Paper elevation={0} sx={{ border: '1px solid', borderColor: 'divider', borderRadius: 3, height: 'calc(100vh - 180px)', display: 'flex', flexDirection: 'column', bgcolor: 'background.paper' }}>
            {!selectedRole ? (
              <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', height: '100%', color: 'text.secondary' }}>
                <SecurityIcon sx={{ fontSize: 64, mb: 2, opacity: 0.2 }} />
                <Typography variant="h6">Selecciona un rol para ver y editar sus permisos</Typography>
              </Box>
            ) : (
              <>
                <Box sx={{ p: 3, borderBottom: '1px solid', borderColor: 'divider', bgcolor: 'background.default', borderTopLeftRadius: 12, borderTopRightRadius: 12 }}>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Box>
                      <Typography variant="h5" sx={{ fontWeight: 'bold' }}>{selectedRole.name}</Typography>
                      <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
                        {selectedRole.description || 'Sin descripciÃ³n'}
                      </Typography>
                    </Box>
                    <Box>
                      {!isEditing ? (
                        <Button variant="outlined" onClick={() => setIsEditing(true)}>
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
                            <Paper 
                              elevation={0}
                              sx={{ 
                                p: 2, 
                                border: '1px solid', 
                                borderColor: hasPerm ? 'primary.main' : 'divider',
                                bgcolor: hasPerm ? 'primary.50' : 'background.paper',
                                transition: 'all 0.2s',
                                '&:hover': {
                                  borderColor: isEditing ? 'primary.main' : 'divider',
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
                                      <Typography variant="body1" sx={{ fontWeight: hasPerm ? 600 : 400, color: hasPerm ? 'primary.main' : 'text.primary' }}>
                                        {perm.name}
                                      </Typography>
                                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
                                        {perm.description || 'Sin descripciÃ³n'}
                                      </Typography>
                                    </Box>
                                  }
                                  sx={{ m: 0, alignItems: 'flex-start', '& .MuiFormControlLabel-label': { flexGrow: 1, ml: 1 } }}
                                />
                              </FormGroup>
                            </Paper>
                          </Grid>
                        );
                      })}
                    </Grid>
                  )}
                </Box>
              </>
            )}
          </Paper>
        </Grid>
      </Grid>

      {/* Create Role Dialog */}
      <Dialog open={isCreateOpen} onClose={() => setIsCreateOpen(false)} maxWidth="sm" fullWidth>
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
      </Dialog>
      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete role "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}
