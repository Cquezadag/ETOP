import React, { useState } from 'react';
import { useNotificationPreferences, useCreateNotificationPreference, useUpdateNotificationPreference, useDeleteNotificationPreference } from '../hooks/useRules';
import { NotificationPreference } from '../api/types';
import { useAuth } from '../auth/AuthContext';

const channelIcons: Record<string, string> = {
  Console: '💻',
  Webhook: '🔗',
  Email: '📧',
  Slack: '💬',
};

function PrefRow({ pref, onEdit, onDelete, canUpdate, canDelete }: { pref: NotificationPreference; onEdit: (p: NotificationPreference) => void; onDelete: (id: string) => void; canUpdate: boolean; canDelete: boolean }) {
  return (
    <tr style={{ borderBottom: '1px solid var(--border-color)' }}>
      <td style={{ padding: '10px 12px', color: 'var(--text-primary)', fontSize: 13 }}>
        {channelIcons[pref.channel] || '📨'} {pref.channel}
      </td>
      <td style={{ padding: '10px 12px', color: 'var(--text-primary)', fontSize: 13 }}>{pref.recipient}</td>
      <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>{pref.ruleId || 'All Rules'}</td>
      <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>{pref.severityFilter || 'All'}</td>
      <td style={{ padding: '10px 12px' }}>
        <span style={{
          padding: '2px 8px', borderRadius: 6,
          fontSize: 11, fontWeight: 600,
          background: pref.isEnabled ? '#22c55e22' : 'var(--error-bg)',
          color: pref.isEnabled ? '#22c55e' : '#ef4444',
        }}>{pref.isEnabled ? 'Enabled' : 'Disabled'}</span>
      </td>
      <td style={{ padding: '10px 12px', display: 'flex', gap: 6 }}>
        {canUpdate && <button onClick={() => onEdit(pref)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: '#60a5fa', fontSize: 11, cursor: 'pointer' }}>Edit</button>}
        {canDelete && <button onClick={() => onDelete(pref.id)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: '#ef4444', fontSize: 11, cursor: 'pointer' }}>Delete</button>}
      </td>
    </tr>
  );
}

export default function NotificationPreferencesPage() {
  const { hasPermission } = useAuth();
  const { data: prefs, isLoading } = useNotificationPreferences();
  const createPref = useCreateNotificationPreference();
  const updatePref = useUpdateNotificationPreference();
  const deletePref = useDeleteNotificationPreference();
  const [editingPref, setEditingPref] = useState<NotificationPreference | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({
    channel: 'Console', recipient: 'admin@etop.local', ruleId: '', severityFilter: '',
  });
  const canCreate = hasPermission('alarm:create');
  const canUpdate = hasPermission('alarm:update');
  const canDelete = hasPermission('alarm:delete');

  const handleSubmit = async () => {
    const payload = {
      ...form,
      ruleId: form.ruleId || null,
      severityFilter: form.severityFilter || null,
      isEnabled: true,
    };
    if (editingPref) {
      await updatePref.mutateAsync({ id: editingPref.id, updates: payload });
      setEditingPref(null);
    } else {
      await createPref.mutateAsync(payload);
      setShowCreate(false);
    }
    setForm({ channel: 'Console', recipient: 'admin@etop.local', ruleId: '', severityFilter: '' });
  };

  const handleDelete = async (id: string) => {
    if (confirm('Delete this notification preference?')) {
      await deletePref.mutateAsync(id);
    }
  };

  if (isLoading) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>Loading notification preferences...</div>;

  return (
    <div style={{ padding: 24, maxWidth: 1000 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700, color: 'var(--text-primary)', margin: 0 }}>Notification Preferences</h1>
        {canCreate && (
          <button onClick={() => { setShowCreate(true); setEditingPref(null); }} style={{
            padding: '8px 16px', borderRadius: 8, background: '#3b82f6', border: 'none',
            color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer',
          }}>+ New Preference</button>
        )}
      </div>

      {(showCreate || editingPref) && (
        <div style={{ background: 'var(--bg-paper)', borderRadius: 12, padding: 20, border: '1px solid var(--border-color)', marginBottom: 20 }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{editingPref ? 'Edit Preference' : 'Create Preference'}</h3>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 12 }}>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Channel</label>
              <select value={form.channel} onChange={e => setForm({ ...form, channel: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="Console">Console</option>
                <option value="Webhook">Webhook</option>
                <option value="Email">Email</option>
                <option value="Slack">Slack</option>
              </select>
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Recipient</label>
              <input type="text" value={form.recipient} onChange={e => setForm({ ...form, recipient: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }} />
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Rule ID (blank = all)</label>
              <input type="text" value={form.ruleId} onChange={e => setForm({ ...form, ruleId: e.target.value })}
                placeholder="e.g. LOW_RSSI"
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }} />
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Severity Filter (blank = all)</label>
              <select value={form.severityFilter} onChange={e => setForm({ ...form, severityFilter: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="">All Severities</option>
                <option value="Critical">Critical Only</option>
                <option value="High">High+</option>
                <option value="Medium">Medium+</option>
              </select>
            </div>
          </div>
          <div style={{ display: 'flex', gap: 8, marginTop: 16 }}>
            <button onClick={handleSubmit} style={{ padding: '8px 20px', borderRadius: 8, background: '#3b82f6', border: 'none', color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer' }}>
              {editingPref ? 'Update' : 'Create'}
            </button>
            <button onClick={() => { setShowCreate(false); setEditingPref(null); }} style={{ padding: '8px 20px', borderRadius: 8, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: 'var(--text-secondary)', fontSize: 13, cursor: 'pointer' }}>Cancel</button>
          </div>
        </div>
      )}

      <div style={{ background: 'var(--bg-paper)', borderRadius: 12, border: '1px solid var(--border-color)', overflow: 'hidden' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr style={{ background: 'var(--bg-default)' }}>
              {['Channel', 'Recipient', 'Rule', 'Severity', 'Status', ''].map(h => (
                <th key={h} style={{ padding: '10px 12px', textAlign: 'left', color: 'var(--text-secondary)', fontSize: 12, fontWeight: 600 }}>{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {prefs?.map(pref => (
              <PrefRow key={pref.id} pref={pref} onEdit={setEditingPref} onDelete={handleDelete} canUpdate={canUpdate} canDelete={canDelete} />
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
