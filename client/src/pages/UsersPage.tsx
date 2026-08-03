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
} from '@mui/material';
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
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4" sx={{ fontWeight: 700 }}>{t('users.title')}</Typography>
        {canCreateUsers && (
          <Button
            variant="contained"
            color="primary"
            startIcon={<AddIcon />}
            onClick={() => setShowCreateModal(true)}
          >
            New User
          </Button>
        )}
      </Box>

      {/* Search */}
      <Box sx={{ mb: 3 }}>
        <TextField
          label={t("users.search")}
          variant="outlined"
          size="small"
          value={search}
          onChange={(e) => { setSearch(e.target.value); setPage(1); }}
          sx={{ width: 300 }}
        />
      </Box>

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
          <TableContainer component={Paper} elevation={2}>
            <Table sx={{ minWidth: 650 }}>
              <TableHead sx={{ backgroundColor: 'background.default' }}>
                <TableRow>
                  <TableCell sx={{ fontWeight: 600 }}>User</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>Roles</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>{t("users.table.status")}</TableCell>
                  <TableCell sx={{ fontWeight: 600 }}>Last Login</TableCell>
                  {canManageUsers && <TableCell align="right" sx={{ fontWeight: 600 }}>{t("users.table.actions")}</TableCell>}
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
                    <TableRow key={u.id} sx={{ '&:last-child td, &:last-child th': { border: 0 }, '&:hover': { backgroundColor: 'action.hover' } }}>
                      <TableCell>
                        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                          <Avatar
                            sx={{
                              width: 36,
                              height: 36,
                              bgcolor: u.id === currentUser?.tenantId ? 'primary.main' : 'action.disabledBackground',
                              color: u.id === currentUser?.tenantId ? 'primary.contrastText' : 'text.secondary',
                              fontWeight: 600,
                            }}
                          >
                            {u.displayName?.charAt(0)?.toUpperCase() || u.email.charAt(0).toUpperCase()}
                          </Avatar>
                          <Box>
                            <Typography variant="body2" sx={{ fontWeight: 600 }}>{u.displayName}</Typography>
                            <Typography variant="caption" color="text.secondary">{u.email}</Typography>
                          </Box>
                        </Box>
                      </TableCell>
                      <TableCell>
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
                          sx={{ fontWeight: 600 }}
                        />
                      </TableCell>
                      <TableCell sx={{ color: 'text.secondary' }}>
                        {u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleDateString() : 'Never'}
                      </TableCell>
                      {canManageUsers && (
                        <TableCell align="right">
                          <Box sx={{ display: 'flex', gap: 1, justifyContent: 'flex-end' }}>
                            {canUpdateUsers && (
                              <Button
                                size="small"
                                variant="outlined"
                                color="primary"
                                onClick={() => setEditingUser(u)}
                              >
                                Edit
                              </Button>
                            )}
                            {canDeleteUsers && u.id !== currentUser?.id && (
                              <Button
                                size="small"
                                variant="outlined"
                                color={u.status === 'Active' ? 'error' : 'success'}
                                onClick={() => handleToggleStatus(u.id, u.status)}
                              >
                                {u.status === 'Active' ? 'Deactivate' : 'Activate'}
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

          {data.totalPages > 1 && (
            <Box sx={{ display: 'flex', justifyContent: 'center', mt: 3 }}>
              <Pagination
                count={data.totalPages}
                page={page}
                onChange={(_, value) => setPage(value)}
                color="primary"
              />
            </Box>
          )}

          <Typography variant="caption" align="center" color="text.secondary" sx={{ mt: 2, display: 'block' }}>
            Showing {data.users.length} of {data.totalCount} users
          </Typography>
        </>
      )}

      {/* Create User Dialog */}
      <Dialog open={showCreateModal} onClose={() => { setShowCreateModal(false); setFormError(''); }} fullWidth maxWidth="sm">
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
          />
          <TextField
            label="Display Name"
            type="text"
            fullWidth
            margin="normal"
            value={createForm.displayName}
            onChange={e => setCreateForm({ ...createForm, displayName: e.target.value })}
          />
          <TextField
            label="Password"
            type="password"
            fullWidth
            margin="normal"
            value={createForm.password}
            onChange={e => setCreateForm({ ...createForm, password: e.target.value })}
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
                    />
                  }
                  label={
                    <Box>
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>{r.name}</Typography>
                      {r.description && <Typography variant="caption" color="text.secondary">{r.description}</Typography>}
                    </Box>
                  }
                  sx={{ mb: 1 }}
                />
              ))}
            </FormGroup>
          </Paper>
        </DialogContent>
        <DialogActions sx={{ p: 2 }}>
          <Button onClick={() => { setShowCreateModal(false); setFormError(''); }} color="inherit">
            Cancel
          </Button>
          <Button
            onClick={handleCreate}
            variant="contained"
            color="primary"
            disabled={!createForm.email || !createForm.displayName || !createForm.password}
          >
            Create User
          </Button>
        </DialogActions>
      </Dialog>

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
    <Dialog open={true} onClose={onClose} fullWidth maxWidth="sm">
      <DialogTitle>
        <Typography variant="h6" sx={{ fontWeight: 700 }}>Edit User: {user.displayName}</Typography>
        <Typography variant="body2" color="text.secondary">{user.email}</Typography>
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
                  />
                }
                label={
                  <Box>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>{r.name}</Typography>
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
        />
      </DialogContent>
      <DialogActions sx={{ p: 2 }}>
        <Button onClick={onClose} color="inherit">
          Cancel
        </Button>
        <Button
          onClick={() => onSave(user.id, selectedRoleIds, newPassword)}
          variant="contained"
          color="primary"
        >
          Save Changes
        </Button>
      </DialogActions>
    </Dialog>
  );
}
