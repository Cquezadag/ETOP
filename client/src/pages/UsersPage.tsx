import React, { useState, useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';
import { api } from '../api/client';
import { UserDto, RoleDto, PaginatedUsersResult } from '../api/types';
import {
  Box,
  Typography,
  Button,
  TextField,
  Paper,
  Card,
  CardContent,
  CardActions,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  CircularProgress,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  FormGroup,
  FormControlLabel,
  Checkbox,
  Avatar,
  Pagination,
  useTheme,
  alpha,
} from '@mui/material';
import GlassCard from '../components/GlassCard';
import GlassModal from '../components/GlassModal';;
import AddIcon from '@mui/icons-material/Add';

function getStatusColor(status: string): "default" | "primary" | "secondary" | "error" | "info" | "success" | "warning" {
  switch (status) {
    case 'Active': return 'success';
    case 'Inactive': return 'default';
    case 'Suspended': return 'error';
    case 'PendingActivation': return 'warning';
    default: return 'default';
  }
}

export default function UsersPage() {
  const { t } = useTranslation();
  const { user: currentUser, hasPermission } = useAuth();
  const [data, setData] = useState<PaginatedUsersResult | null>(null);
  const [roles, setRoles] = useState<RoleDto[]>([]);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
  const [confirmState, setConfirmState] = useState({ open: false, id: '' });
  const [error, setError] = useState('');
  
  const [showCreateModal, setShowCreateModal] = useState(false);
  const [editingUser, setEditingUser] = useState<UserDto | null>(null);
  const [createForm, setCreateForm] = useState({ email: '', displayName: '', password: '', roleIds: [] as string[] });
  const [formError, setFormError] = useState('');

  const canManageUsers = hasPermission('user:create') || hasPermission('user:update') || hasPermission('user:delete');
  const canCreateUsers = hasPermission('user:create');
  const canUpdateUsers = hasPermission('user:update');
  const canDeleteUsers = hasPermission('user:delete');

  const loadUsers = async () => {
    setLoading(true);
    setError('');
    try {
      const result = await api.getUsers(page, 20, search || undefined);
      setData(result);
    } catch (e: any) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  };

  const loadRoles = async () => {
    try {
      const result = await api.getRoles();
      setRoles(result);
    } catch {}
  };

  useEffect(() => { loadUsers(); }, [page, search]);
  useEffect(() => { loadRoles(); }, []);

  const handleCreate = async () => {
    setFormError('');
    try {
      await api.createUser(createForm);
      setShowCreateModal(false);
      setCreateForm({ email: '', displayName: '', password: '', roleIds: [] });
      loadUsers();
    } catch (e: any) {
      setFormError(e.message);
    }
  };

  const handleToggleStatus = async (userId: string, currentStatus: string) => {
    try {
      if (currentStatus === 'Active') {
        await api.deactivateUser(userId);
      } else {
        await api.activateUser(userId);
      }
      loadUsers();
    } catch (e: any) {
      alert(e.message);
    }
  };

  const handleUpdateRoles = async (userId: string, roleIds: string[], newPassword?: string) => {
    try {
      await api.updateUserRoles(userId, roleIds);
      if (newPassword) {
        await api.changePassword(userId, newPassword);
      }
      setEditingUser(null);
      loadUsers();
    } catch (e: any) {
      alert(e.message);
    }
  };

  return (
    <Box sx={{ px: { xs: 2, sm: 3 }, pb: 6 }}>
      {/* Page Header */}
      <Box sx={{ mb: { xs: 3, sm: 4 }, display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexDirection: { xs: 'column', sm: 'row' }, gap: 2 }}>
        <Box>
          <Typography variant="h4" sx={{ fontWeight: 800, fontSize: { xs: '1.5rem', sm: '2rem' } }}>{t('nav.users')}</Typography>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5, fontWeight: 500 }}>{t('users.subtitle')}</Typography>
        </Box>
        {canCreateUsers && <Button variant="contained" startIcon={<AddIcon />} onClick={() => setShowCreateModal(true)} sx={{ borderRadius: 2, fontWeight: 700, px: 3, width: { xs: '100%', sm: 'auto' } }}>{t('users.newUser')}</Button>}
      </Box>

      {/* Search */}
        <GlassCard sx={{ mb: 3, p: 2 }}>
          <TextField
            label={t("users.search")}
            variant="outlined"
            size="small"
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            sx={{ width: { xs: '100%', sm: 350 } }}
          />
        </GlassCard>

      {loading && (
        <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
          <CircularProgress />
        </Box>
      )}
      
      {error && (
        <Alert severity="error" sx={{ mb: 3 }}>{error}</Alert>
      )}

      {!loading && data && (
        <>
          {/* Mobile card layout */}
          <Box sx={{ display: { xs: 'grid', md: 'none' }, gridTemplateColumns: '1fr', gap: 2, mb: 3 }}>
            {data?.users?.map((u) => (
              <GlassCard key={u.id}>
                <CardContent>
                  <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, mb: 1.5 }}>
                    <Avatar sx={{ bgcolor: 'primary.main', fontWeight: 700, background: 'linear-gradient(135deg, #1976d2, #9c27b0)' }}>{u.displayName?.[0] || u.email[0]}</Avatar>
                    <Box sx={{ flex: 1, minWidth: 0 }}>
                      <Typography variant="body1" sx={{ fontWeight: 700, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{u.displayName || u.email}</Typography>
                      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{u.email}</Typography>
                    </Box>
                    <Chip label={u.status} size="small" color={getStatusColor(u.status)} sx={{ fontWeight: 700 }} />
                  </Box>
                  <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', mb: 1 }}>
                    {u.roles?.map(r => <Chip key={r.id} label={r.name} size="small" variant="outlined" sx={{ fontSize: '0.65rem', fontWeight: 600 }} />)}
                  </Box>
                </CardContent>
                <CardActions sx={{ px: 2, pb: 2, pt: 0, gap: 1 }}>
                  {canUpdateUsers && <Button size="small" variant="outlined" onClick={() => { setEditingUser(u); setCreateForm({ email: u.email, displayName: u.displayName || '', password: '', roleIds: u.roles?.map(r => r.id) || [] }); setShowCreateModal(true); }} sx={{ flex: 1, borderRadius: 2 }}>{t('devices.edit')}</Button>}
                  {canDeleteUsers && currentUser?.id !== u.id && <Button size="small" variant="outlined" color="error" onClick={() => setConfirmState({ open: true, id: u.id })} sx={{ flex: 1, borderRadius: 2 }}>{t('devices.delete')}</Button>}
                </CardActions>
              </GlassCard>
            ))}
          </Box>

          {/* Desktop table layout */}
          <GlassCard sx={{ overflow: 'hidden', display: { xs: 'none', md: 'block' } }}>
            <TableContainer>
              <Table sx={{ minWidth: { xs: 400, sm: 600 } }}>
                <TableHead sx={{ '& th': { fontWeight: 700, borderBottom: '2px solid', borderColor: 'divider' } }}>
                  <TableRow>
                    <TableCell sx={{ fontWeight: 700, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('users.table.name')}</TableCell>
                    <TableCell sx={{ fontWeight: 700, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', md: 'table-cell' } }}>{t('users.table.role')}</TableCell>
                    <TableCell sx={{ fontWeight: 700, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('users.table.status')}</TableCell>
                    <TableCell sx={{ fontWeight: 700, fontSize: { xs: '0.75rem', sm: '0.875rem' }, display: { xs: 'none', lg: 'table-cell' } }}>Last Login</TableCell>
                    {canManageUsers && <TableCell align="right" sx={{ fontWeight: 700, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{t('users.table.actions')}</TableCell>}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.users.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={5} align="center" sx={{ py: 4, color: 'text.secondary' }}>
                        No users found
                      </TableCell>
                    </TableRow>
                  ) : (
                    data.users.map((u) => (
                      <TableRow key={u.id} sx={{ '&:hover': { bgcolor: 'action.hover' }, transition: 'background 0.15s', '&:last-child td': { border: 0 } }}>
                        <TableCell>
                          <Box sx={{ display: 'flex', alignItems: 'center', gap: { xs: 1, sm: 2 } }}>
                            <Avatar
                              sx={{
                                width: { xs: 30, sm: 36 },
                                height: { xs: 30, sm: 36 },
                                bgcolor: u.id === currentUser?.tenantId ? 'primary.main' : 'action.disabledBackground',
                                color: u.id === currentUser?.tenantId ? 'primary.contrastText' : 'text.secondary',
                                fontWeight: 600,
                                fontSize: { xs: '0.8rem', sm: '1rem' },
                              }}
                            >
                              {u.displayName?.charAt(0)?.toUpperCase() || u.email.charAt(0).toUpperCase()}
                            </Avatar>
                            <Box>
                              <Typography variant="body2" sx={{ fontWeight: 600, fontSize: { xs: '0.8rem', sm: '0.875rem' } }}>{u.displayName}</Typography>
                              <Typography variant="caption" color="text.secondary" sx={{ fontSize: { xs: '0.65rem', sm: '0.75rem' } }}>{u.email}</Typography>
                            </Box>
                          </Box>
                        </TableCell>
                        <TableCell sx={{ display: { xs: 'none', md: 'table-cell' } }}>
                          <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                            {u.roles.map((r) => (
                              <Chip
                                key={r.id}
                                label={r.name}
                                size="small"
                                color={r.name === 'Admin' ? 'error' : r.name === 'Operator' ? 'primary' : 'default'}
                                variant={r.name === 'Admin' ? 'filled' : 'outlined'}
                                sx={{ fontWeight: 600, height: 24 }}
                              />
                            ))}
                            {u.roles.length === 0 && <Typography variant="caption" color="text.secondary">No roles</Typography>}
                          </Box>
                        </TableCell>
                        <TableCell>
                          <Chip
                            label={u.status}
                            size="small"
                            color={getStatusColor(u.status)}
                            sx={{ fontWeight: 600, fontSize: { xs: '0.7rem', sm: '0.75rem' } }}
                          />
                        </TableCell>
                        <TableCell sx={{ color: 'text.secondary', display: { xs: 'none', lg: 'table-cell' }, fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>
                          {u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleDateString() : 'Never'}
                        </TableCell>
                        {canManageUsers && (
                          <TableCell align="right">
                            <Box sx={{ display: 'flex', gap: 0.5, justifyContent: 'flex-end', flexDirection: { xs: 'column', sm: 'row' } }}>
                              {canUpdateUsers && (
                                <Button
                                  size="small"
                                  variant="outlined"
                                  color="primary"
                                  onClick={() => setEditingUser(u)}
                                  sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}
                                >
                                  {t('devices.edit')}
                                </Button>
                              )}
                              {canDeleteUsers && u.id !== currentUser?.id && (
                                <Button
                                  size="small"
                                  variant="outlined"
                                  color={u.status === 'Active' ? 'error' : 'success'}
                                  onClick={() => handleToggleStatus(u.id, u.status)}
                                  sx={{ fontSize: { xs: '0.7rem', sm: '0.8rem' }, minWidth: 0, px: 1 }}
                                >
                                  {u.status === 'Active' ? t('users.inactive') : t('users.active')}
                                </Button>
                              )}
                            </Box>
                          </TableCell>
                        )}
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
            </TableContainer>
          </GlassCard>

          {data.totalPages > 1 && (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
              <Pagination
                count={data.totalPages}
                page={page}
                onChange={(_, value) => setPage(value)}
                color="primary"
                size="small"
              />
            </Box>
          )}

          <Typography variant="caption" align="center" color="text.secondary" sx={{ mt: 2, display: 'block' }}>
            Showing {data.users.length} of {data.totalCount} users
          </Typography>
        </>
      )}

      {/* Create User Dialog */}
      <GlassModal open={showCreateModal} onClose={() => { setShowCreateModal(false); setFormError(''); }} fullWidth maxWidth="sm" fullScreen={!window.matchMedia('(min-width:600px)').matches}>
        <DialogTitle sx={{ fontWeight: 700 }}>Create User</DialogTitle>
        <DialogContent dividers>
          {formError && <Alert severity="error" sx={{ mb: 2 }}>{formError}</Alert>}
          <TextField
            label="Email"
            type="email"
            fullWidth
            margin="normal"
            value={createForm.email}
            onChange={e => setCreateForm({ ...createForm, email: e.target.value })}
            size="small"
          />
          <TextField
            label="Display Name"
            type="text"
            fullWidth
            margin="normal"
            value={createForm.displayName}
            onChange={e => setCreateForm({ ...createForm, displayName: e.target.value })}
            size="small"
          />
          <TextField
            label="Password"
            type="password"
            fullWidth
            margin="normal"
            value={createForm.password}
            onChange={e => setCreateForm({ ...createForm, password: e.target.value })}
            size="small"
          />
          
          <Typography variant="subtitle2" sx={{ mt: 2, mb: 1, fontWeight: 600 }}>Roles</Typography>
          <Paper variant="outlined" sx={{ p: 2 }}>
            <FormGroup>
              {roles.map(r => (
                <FormControlLabel
                  key={r.id}
                  control={
                    <Checkbox
                      checked={createForm.roleIds.includes(r.id)}
                      onChange={e => {
                        if (e.target.checked) {
                          setCreateForm({ ...createForm, roleIds: [...createForm.roleIds, r.id] });
                        } else {
                          setCreateForm({ ...createForm, roleIds: createForm.roleIds.filter(id => id !== r.id) });
                        }
                      }}
                      size="small"
                    />
                  }
                  label={
                    <Box>
                      <Typography variant="body2" sx={{ fontWeight: 600, fontSize: '0.875rem' }}>{r.name}</Typography>
                      {r.description && <Typography variant="caption" color="text.secondary">{r.description}</Typography>}
                    </Box>
                  }
                  sx={{ mb: 1 }}
                />
              ))}
            </FormGroup>
          </Paper>
        </DialogContent>
        <DialogActions sx={{ p: 2, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
          <Button onClick={() => { setShowCreateModal(false); setFormError(''); }} color="inherit" sx={{ width: { xs: '100%', sm: 'auto' } }}>
            {t('rules.cancel')}
          </Button>
          <Button
            onClick={handleCreate}
            variant="contained"
            color="primary"
            disabled={!createForm.email || !createForm.displayName || !createForm.password}
            sx={{ width: { xs: '100%', sm: 'auto' } }}
          >
            {t('users.newUser')}
          </Button>
        </DialogActions>
      </GlassModal>

      {/* Edit User Modal */}
      {editingUser && (
        <EditUserModal
          user={editingUser}
          roles={roles}
          onSave={handleUpdateRoles}
          onClose={() => setEditingUser(null)}
        />
      )}

    </Box>
  );
}

function EditUserModal({ user, roles, onSave, onClose }: { user: UserDto; roles: RoleDto[]; onSave: (userId: string, roleIds: string[], newPassword?: string) => Promise<void>; onClose: () => void }) {
  const [selectedRoleIds, setSelectedRoleIds] = useState<string[]>(user.roles.map(r => r.id));
  const [newPassword, setNewPassword] = useState<string>('');

  const toggleRole = (roleId: string) => {
    setSelectedRoleIds(prev =>
      prev.includes(roleId) ? prev.filter(id => id !== roleId) : [...prev, roleId]
    );
  };

  return (
    <GlassModal open={true} onClose={onClose} fullWidth maxWidth="sm" fullScreen={!window.matchMedia('(min-width:600px)').matches}>
      <DialogTitle>
        <Typography variant="h6" sx={{ fontWeight: 700, fontSize: { xs: '1.1rem', sm: '1.25rem' } }}>Edit User: {user.displayName}</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ fontSize: { xs: '0.75rem', sm: '0.875rem' } }}>{user.email}</Typography>
      </DialogTitle>
      <DialogContent dividers>
        <Typography variant="subtitle2" sx={{ mb: 1, fontWeight: 600 }}>Roles</Typography>
        <Paper variant="outlined" sx={{ p: 2 }}>
          <FormGroup>
            {roles.map(r => (
              <FormControlLabel
                key={r.id}
                control={
                  <Checkbox
                    checked={selectedRoleIds.includes(r.id)}
                    onChange={() => toggleRole(r.id)}
                    size="small"
                  />
                }
                label={
                  <Box>
                    <Typography variant="body2" sx={{ fontWeight: 600, fontSize: '0.875rem' }}>{r.name}</Typography>
                    {r.description && <Typography variant="caption" color="text.secondary">{r.description}</Typography>}
                  </Box>
                }
                sx={{ mb: 1 }}
              />
            ))}
          </FormGroup>
        </Paper>
        <Typography variant="subtitle2" sx={{ mt: 2, mb: 1, fontWeight: 600 }}>Change Password (Optional)</Typography>
        <TextField
          fullWidth
          type="password"
          placeholder="Enter new password"
          value={newPassword}
          onChange={(e) => setNewPassword(e.target.value)}
          helperText="Leave blank if you don't want to change the password. Passwords must be at least 8 characters, include an uppercase letter, lowercase letter, and a number."
          size="small"
        />
      </DialogContent>
      <DialogActions sx={{ p: 2, flexDirection: { xs: 'column', sm: 'row' }, gap: 1 }}>
        <Button onClick={onClose} color="inherit" sx={{ width: { xs: '100%', sm: 'auto' } }}>
          Cancel
        </Button>
        <Button
          onClick={() => onSave(user.id, selectedRoleIds, newPassword)}
          variant="contained"
          color="primary"
          sx={{ width: { xs: '100%', sm: 'auto' } }}
        >
          Save Changes
        </Button>
      </DialogActions>
    </GlassModal>
  );
}
