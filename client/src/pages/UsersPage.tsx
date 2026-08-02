import React, { useState, useEffect } from 'react';
import { useAuth } from '../auth/AuthContext';
import { api } from '../api/client';
import { UserDto, RoleDto, PaginatedUsersResult } from '../api/types';

const statusColors: Record<string, string> = {
  Active: '#22c55e',
  Inactive: '#8888aa',
  Suspended: '#ef4444',
  PendingActivation: '#eab308',
};

export default function UsersPage() {
  const { user: currentUser, hasPermission } = useAuth();
  const [data, setData] = useState<PaginatedUsersResult | null>(null);
  const [roles, setRoles] = useState<RoleDto[]>([]);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [loading, setLoading] = useState(true);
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

  const handleUpdateRoles = async (userId: string, roleIds: string[]) => {
    try {
      await api.updateUserRoles(userId, roleIds);
      loadUsers();
    } catch (e: any) {
      alert(e.message);
    }
  };

  return (
    <div style={{ padding: 24, maxWidth: 1400 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700, color: '#e0e0ff', margin: 0 }}>Users</h1>
        {canCreateUsers && (
          <button
            onClick={() => setShowCreateModal(true)}
            style={{
              padding: '10px 20px',
              borderRadius: 8,
              background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
              border: 'none',
              color: '#fff',
              fontSize: 14,
              fontWeight: 600,
              cursor: 'pointer',
            }}
          >
            + New User
          </button>
        )}
      </div>

      {/* Search */}
      <div style={{ marginBottom: 20 }}>
        <input
          type="text"
          placeholder="Search users..."
          value={search}
          onChange={e => { setSearch(e.target.value); setPage(1); }}
          style={{
            width: 300,
            padding: '10px 14px',
            borderRadius: 8,
            background: '#1a1a2e',
            border: '1px solid #2a2a4a',
            color: '#e0e0ff',
            fontSize: 14,
          }}
        />
      </div>

      {loading && <div style={{ color: '#8888aa', padding: 40, textAlign: 'center' }}>Loading...</div>}
      {error && <div style={{ color: '#ef4444', padding: 20 }}>{error}</div>}

      {!loading && data && (
        <>
          {/* Users Table */}
          <div style={{
            background: '#1a1a2e',
            borderRadius: 12,
            border: '1px solid #2a2a4a',
            overflow: 'hidden',
          }}>
            <table style={{ width: '100%', borderCollapse: 'collapse' }}>
              <thead>
                <tr style={{ borderBottom: '1px solid #2a2a4a' }}>
                  <th style={{ padding: '14px 16px', textAlign: 'left', fontSize: 12, fontWeight: 600, color: '#8888aa', textTransform: 'uppercase', letterSpacing: '0.05em' }}>User</th>
                  <th style={{ padding: '14px 16px', textAlign: 'left', fontSize: 12, fontWeight: 600, color: '#8888aa', textTransform: 'uppercase', letterSpacing: '0.05em' }}>Roles</th>
                  <th style={{ padding: '14px 16px', textAlign: 'left', fontSize: 12, fontWeight: 600, color: '#8888aa', textTransform: 'uppercase', letterSpacing: '0.05em' }}>Status</th>
                  <th style={{ padding: '14px 16px', textAlign: 'left', fontSize: 12, fontWeight: 600, color: '#8888aa', textTransform: 'uppercase', letterSpacing: '0.05em' }}>Last Login</th>
                  {canManageUsers && <th style={{ padding: '14px 16px', textAlign: 'right', fontSize: 12, fontWeight: 600, color: '#8888aa', textTransform: 'uppercase', letterSpacing: '0.05em' }}>Actions</th>}
                </tr>
              </thead>
              <tbody>
                {data.users.length === 0 ? (
                  <tr>
                    <td colSpan={5} style={{ padding: 40, textAlign: 'center', color: '#8888aa' }}>No users found</td>
                  </tr>
                ) : data.users.map(u => (
                  <tr key={u.id} style={{ borderBottom: '1px solid #2a2a4a' }}>
                    <td style={{ padding: '14px 16px' }}>
                      <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                        <div style={{
                          width: 36, height: 36, borderRadius: 8,
                          background: u.id === currentUser?.tenantId ? 'linear-gradient(135deg, #60a5fa, #a78bfa)' : '#2a2a4a',
                          display: 'flex', alignItems: 'center', justifyContent: 'center',
                          fontSize: 14, fontWeight: 600, color: '#e0e0ff',
                        }}>
                          {u.displayName?.charAt(0)?.toUpperCase() || u.email.charAt(0).toUpperCase()}
                        </div>
                        <div>
                          <div style={{ fontSize: 14, fontWeight: 600, color: '#e0e0ff' }}>{u.displayName}</div>
                          <div style={{ fontSize: 12, color: '#8888aa' }}>{u.email}</div>
                        </div>
                      </div>
                    </td>
                    <td style={{ padding: '14px 16px' }}>
                      <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                        {u.roles.map(r => (
                          <span key={r.id} style={{
                            padding: '3px 8px', borderRadius: 4,
                            background: r.name === 'Admin' ? '#3b1a1a' : r.name === 'Operator' ? '#1a2a3b' : '#1a1a2a',
                            color: r.name === 'Admin' ? '#ef4444' : r.name === 'Operator' ? '#60a5fa' : '#8888aa',
                            fontSize: 11, fontWeight: 600,
                          }}>
                            {r.name}
                          </span>
                        ))}
                        {u.roles.length === 0 && <span style={{ color: '#8888aa', fontSize: 12 }}>No roles</span>}
                      </div>
                    </td>
                    <td style={{ padding: '14px 16px' }}>
                      <span style={{
                        padding: '4px 10px', borderRadius: 12,
                        background: `${statusColors[u.status] || '#8888aa'}20`,
                        color: statusColors[u.status] || '#8888aa',
                        fontSize: 12, fontWeight: 600,
                      }}>
                        {u.status}
                      </span>
                    </td>
                    <td style={{ padding: '14px 16px', fontSize: 13, color: '#8888aa' }}>
                      {u.lastLoginAt ? new Date(u.lastLoginAt).toLocaleDateString() : 'Never'}
                    </td>
                    {canManageUsers && (
                      <td style={{ padding: '14px 16px', textAlign: 'right' }}>
                        <div style={{ display: 'flex', gap: 8, justifyContent: 'flex-end' }}>
                          {canUpdateUsers && (
                            <button
                              onClick={() => setEditingUser(u)}
                              style={{
                                padding: '6px 12px', borderRadius: 6,
                                background: '#1a1a3a', border: '1px solid #2a2a4a',
                                color: '#60a5fa', fontSize: 12, cursor: 'pointer',
                              }}
                            >
                              Edit
                            </button>
                          )}
                          {canDeleteUsers && u.id !== currentUser?.tenantId && (
                            <button
                              onClick={() => handleToggleStatus(u.id, u.status)}
                              style={{
                                padding: '6px 12px', borderRadius: 6,
                                background: u.status === 'Active' ? '#2a1a1a' : '#1a2a1a',
                                border: `1px solid ${u.status === 'Active' ? '#ef444440' : '#22c55e40'}`,
                                color: u.status === 'Active' ? '#ef4444' : '#22c55e',
                                fontSize: 12, cursor: 'pointer',
                              }}
                            >
                              {u.status === 'Active' ? 'Deactivate' : 'Activate'}
                            </button>
                          )}
                        </div>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {/* Pagination */}
          {data.totalPages > 1 && (
            <div style={{ display: 'flex', justifyContent: 'center', gap: 8, marginTop: 20 }}>
              {Array.from({ length: data.totalPages }, (_, i) => i + 1).map(p => (
                <button
                  key={p}
                  onClick={() => setPage(p)}
                  style={{
                    padding: '8px 12px', borderRadius: 6,
                    background: p === page ? '#60a5fa' : '#1a1a2e',
                    border: '1px solid #2a2a4a',
                    color: p === page ? '#fff' : '#8888aa',
                    fontSize: 13, cursor: 'pointer',
                  }}
                >
                  {p}
                </button>
              ))}
            </div>
          )}

          <div style={{ textAlign: 'center', marginTop: 12, fontSize: 12, color: '#8888aa' }}>
            Showing {data.users.length} of {data.totalCount} users
          </div>
        </>
      )}

      {/* Create User Modal */}
      {showCreateModal && (
        <div style={{
          position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.7)',
          display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 1000,
        }}>
          <div style={{
            background: '#1a1a2e', borderRadius: 12, border: '1px solid #2a2a4a',
            padding: 32, width: 480, maxHeight: '90vh', overflow: 'auto',
          }}>
            <h2 style={{ fontSize: 18, fontWeight: 700, color: '#e0e0ff', margin: '0 0 24px' }}>Create User</h2>

            {formError && <div style={{ padding: '10px 14px', borderRadius: 8, background: '#2a1a1a', color: '#ef4444', fontSize: 13, marginBottom: 16 }}>{formError}</div>}

            <div style={{ marginBottom: 16 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600, color: '#8888aa', marginBottom: 6 }}>Email</label>
              <input
                type="email"
                value={createForm.email}
                onChange={e => setCreateForm({ ...createForm, email: e.target.value })}
                style={{
                  width: '100%', padding: '10px 14px', borderRadius: 8,
                  background: '#0d0d1a', border: '1px solid #2a2a4a',
                  color: '#e0e0ff', fontSize: 14, boxSizing: 'border-box',
                }}
              />
            </div>

            <div style={{ marginBottom: 16 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600, color: '#8888aa', marginBottom: 6 }}>Display Name</label>
              <input
                type="text"
                value={createForm.displayName}
                onChange={e => setCreateForm({ ...createForm, displayName: e.target.value })}
                style={{
                  width: '100%', padding: '10px 14px', borderRadius: 8,
                  background: '#0d0d1a', border: '1px solid #2a2a4a',
                  color: '#e0e0ff', fontSize: 14, boxSizing: 'border-box',
                }}
              />
            </div>

            <div style={{ marginBottom: 16 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600, color: '#8888aa', marginBottom: 6 }}>Password</label>
              <input
                type="password"
                value={createForm.password}
                onChange={e => setCreateForm({ ...createForm, password: e.target.value })}
                style={{
                  width: '100%', padding: '10px 14px', borderRadius: 8,
                  background: '#0d0d1a', border: '1px solid #2a2a4a',
                  color: '#e0e0ff', fontSize: 14, boxSizing: 'border-box',
                }}
              />
            </div>

            <div style={{ marginBottom: 24 }}>
              <label style={{ display: 'block', fontSize: 13, fontWeight: 600, color: '#8888aa', marginBottom: 8 }}>Roles</label>
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                {roles.map(r => (
                  <label key={r.id} style={{
                    display: 'flex', alignItems: 'center', gap: 10,
                    padding: '10px 14px', borderRadius: 8,
                    background: '#0d0d1a', border: '1px solid #2a2a4a',
                    cursor: 'pointer', fontSize: 13,
                  }}>
                    <input
                      type="checkbox"
                      checked={createForm.roleIds.includes(r.id)}
                      onChange={e => {
                        if (e.target.checked) {
                          setCreateForm({ ...createForm, roleIds: [...createForm.roleIds, r.id] });
                        } else {
                          setCreateForm({ ...createForm, roleIds: createForm.roleIds.filter(id => id !== r.id) });
                        }
                      }}
                      style={{ accentColor: '#60a5fa' }}
                    />
                    <div>
                      <div style={{ color: '#e0e0ff', fontWeight: 600 }}>{r.name}</div>
                      {r.description && <div style={{ color: '#8888aa', fontSize: 11 }}>{r.description}</div>}
                    </div>
                  </label>
                ))}
              </div>
            </div>

            <div style={{ display: 'flex', gap: 12, justifyContent: 'flex-end' }}>
              <button
                onClick={() => { setShowCreateModal(false); setFormError(''); }}
                style={{
                  padding: '10px 20px', borderRadius: 8,
                  background: '#1a1a3a', border: '1px solid #2a2a4a',
                  color: '#8888aa', fontSize: 14, cursor: 'pointer',
                }}
              >
                Cancel
              </button>
              <button
                onClick={handleCreate}
                disabled={!createForm.email || !createForm.displayName || !createForm.password}
                style={{
                  padding: '10px 20px', borderRadius: 8,
                  background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
                  border: 'none', color: '#fff', fontSize: 14, fontWeight: 600,
                  cursor: 'pointer', opacity: (!createForm.email || !createForm.displayName || !createForm.password) ? 0.5 : 1,
                }}
              >
                Create User
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Edit User Modal (Roles) */}
      {editingUser && (
        <EditUserModal
          user={editingUser}
          roles={roles}
          onSave={handleUpdateRoles}
          onClose={() => setEditingUser(null)}
        />
      )}
    </div>
  );
}

function EditUserModal({ user, roles, onSave, onClose }: { user: UserDto; roles: RoleDto[]; onSave: (userId: string, roleIds: string[]) => Promise<void>; onClose: () => void }) {
  const [selectedRoleIds, setSelectedRoleIds] = useState<string[]>(user.roles.map(r => r.id));

  const toggleRole = (roleId: string) => {
    setSelectedRoleIds(prev =>
      prev.includes(roleId) ? prev.filter(id => id !== roleId) : [...prev, roleId]
    );
  };

  return (
    <div style={{
      position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.7)',
      display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 1000,
    }}>
      <div style={{
        background: '#1a1a2e', borderRadius: 12, border: '1px solid #2a2a4a',
        padding: 32, width: 440, maxHeight: '90vh', overflow: 'auto',
      }}>
        <h2 style={{ fontSize: 18, fontWeight: 700, color: '#e0e0ff', margin: '0 0 8px' }}>
          Edit User: {user.displayName}
        </h2>
        <p style={{ fontSize: 13, color: '#8888aa', margin: '0 0 24px' }}>{user.email}</p>

        <div style={{ marginBottom: 24 }}>
          <label style={{ display: 'block', fontSize: 13, fontWeight: 600, color: '#8888aa', marginBottom: 8 }}>Roles</label>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
            {roles.map(r => (
              <label key={r.id} style={{
                display: 'flex', alignItems: 'center', gap: 10,
                padding: '10px 14px', borderRadius: 8,
                background: '#0d0d1a', border: `1px solid ${selectedRoleIds.includes(r.id) ? '#60a5fa40' : '#2a2a4a'}`,
                cursor: 'pointer', fontSize: 13,
              }}>
                <input
                  type="checkbox"
                  checked={selectedRoleIds.includes(r.id)}
                  onChange={() => toggleRole(r.id)}
                  style={{ accentColor: '#60a5fa' }}
                />
                <div>
                  <div style={{ color: '#e0e0ff', fontWeight: 600 }}>{r.name}</div>
                  {r.description && <div style={{ color: '#8888aa', fontSize: 11 }}>{r.description}</div>}
                </div>
              </label>
            ))}
          </div>
        </div>

        <div style={{ display: 'flex', gap: 12, justifyContent: 'flex-end' }}>
          <button
            onClick={onClose}
            style={{
              padding: '10px 20px', borderRadius: 8,
              background: '#1a1a3a', border: '1px solid #2a2a4a',
              color: '#8888aa', fontSize: 14, cursor: 'pointer',
            }}
          >
            Cancel
          </button>
          <button
            onClick={() => onSave(user.id, selectedRoleIds)}
            style={{
              padding: '10px 20px', borderRadius: 8,
              background: 'linear-gradient(135deg, #60a5fa, #a78bfa)',
              border: 'none', color: '#fff', fontSize: 14, fontWeight: 600,
              cursor: 'pointer',
            }}
          >
            Save Changes
          </button>
        </div>
      </div>
    </div>
  );
}
