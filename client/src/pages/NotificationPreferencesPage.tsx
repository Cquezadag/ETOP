import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNotificationPreferences, useCreateNotificationPreference, useUpdateNotificationPreference, useDeleteNotificationPreference } from '../hooks/useRules';
import { NotificationPreference } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';

const channelIcons: Record<string, string> = {
  Console: '💻',
  Webhook: '🔗',
  Email: '📧',
  Slack: '💬',
};

function PrefRow({ pref, onEdit, onDelete, canUpdate, canDelete }: { pref: NotificationPreference; onEdit: (p: NotificationPreference) => void; onDelete: (id: string, name: string) => void; canUpdate: boolean; canDelete: boolean }) {
  const { t } = useTranslation();
  return (
    <tr style={{ borderBottom: '1px solid var(--border-color)' }}>
      <td style={{ padding: '10px 12px', color: 'var(--text-primary)', fontSize: 13 }}>
        {channelIcons[pref.channel] || '📨'} {pref.channel}
      </td>
      <td style={{ padding: '10px 12px', color: 'var(--text-primary)', fontSize: 13 }}>{pref.recipient}</td>
      <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>{pref.ruleId || t('dashboard.active')}</td>
      <td style={{ padding: '10px 12px', color: 'var(--text-secondary)', fontSize: 12 }}>{pref.severityFilter || t('notifications.allSeverities')}</td>
      <td style={{ padding: '10px 12px' }}>
        <span style={{
          padding: '2px 8px', borderRadius: 6,
          fontSize: 11, fontWeight: 600,
          background: pref.isEnabled ? '#22c55e22' : 'var(--error-bg)',
          color: pref.isEnabled ? '#22c55e' : '#ef4444',
        }}>{pref.isEnabled ? t('notifications.enabled') : t('notifications.disabled')}</span>
      </td>
      <td style={{ padding: '10px 12px', display: 'flex', gap: 6 }}>
        {canUpdate && <button onClick={() => onEdit(pref)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: '#60a5fa', fontSize: 11, cursor: 'pointer' }}>{t('devices.edit')}</button>}
        {canDelete && <button onClick={() => onDelete(pref.id, pref.recipient)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: '#ef4444', fontSize: 11, cursor: 'pointer' }}>{t('devices.delete')}</button>}
      </td>
    </tr>
  );
}

export default function NotificationPreferencesPage() {
  const { t } = useTranslation();
  const { hasPermission } = useAuth();
  const { data: prefs, isLoading } = useNotificationPreferences();
  const createPref = useCreateNotificationPreference();
  const updatePref = useUpdateNotificationPreference();
  const deletePref = useDeleteNotificationPreference();
  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });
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

  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = async () => {
    if (confirmState.id) {
      await deletePref.mutateAsync(confirmState.id);
      setConfirmState({ open: false, id: '', name: '' });
    }
  };

  if (isLoading) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>{t('notifications.loading')}</div>;

  return (
    <div style={{ padding: 24, maxWidth: 1000 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700, color: 'var(--text-primary)', margin: 0 }}>{t('notifications.title')}</h1>
        {canCreate && (
          <button onClick={() => { setShowCreate(true); setEditingPref(null); }} style={{
            padding: '8px 16px', borderRadius: 8, background: '#3b82f6', border: 'none',
            color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer',
          }}>{t('notifications.newPreference')}</button>
        )}
      </div>

      {(showCreate || editingPref) && (
        <div style={{ background: 'var(--bg-paper)', borderRadius: 12, padding: 20, border: '1px solid var(--border-color)', marginBottom: 20 }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{editingPref ? 'Edit Preference' : 'Create Preference'}</h3>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 12 }}>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>{t('notifications.channel')}</label>
              <select value={form.channel} onChange={e => setForm({ ...form, channel: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="Console">Console</option>
                <option value="Webhook">Webhook</option>
                <option value="Email">Email</option>
                <option value="Slack">Slack</option>
              </select>
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>{t('notifications.recipient')}</label>
              <input type="text" value={form.recipient} onChange={e => setForm({ ...form, recipient: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }} />
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>{t('notifications.ruleId')}</label>
              <input type="text" value={form.ruleId} onChange={e => setForm({ ...form, ruleId: e.target.value })}
                placeholder="e.g. LOW_RSSI"
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }} />
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>{t('notifications.severityFilter')}</label>
              <select value={form.severityFilter} onChange={e => setForm({ ...form, severityFilter: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="">{t('notifications.allSeverities')}</option>
                <option value="Critical">{t('notifications.criticalOnly')}</option>
                <option value="High">{t('notifications.highPlus')}</option>
                <option value="Medium">{t('notifications.mediumPlus')}</option>
              </select>
            </div>
          </div>
          <div style={{ display: 'flex', gap: 8, marginTop: 16 }}>
            <button onClick={handleSubmit} style={{ padding: '8px 20px', borderRadius: 8, background: '#3b82f6', border: 'none', color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer' }}>
              {editingPref ? 'Update' : 'Create'}
            </button>
            <button onClick={() => { setShowCreate(false); setEditingPref(null); }} style={{ padding: '8px 20px', borderRadius: 8, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: 'var(--text-secondary)', fontSize: 13, cursor: 'pointer' }}>{t('notifications.cancel')}</button>
          </div>
        </div>
      )}

      <div style={{ background: 'var(--bg-paper)', borderRadius: 12, border: '1px solid var(--border-color)', overflow: 'hidden' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr style={{ background: 'var(--bg-default)' }}>
              {[t('notifications.table.channel'), t('notifications.table.recipient'), t('notifications.table.rule'), t('notifications.table.severity'), t('notifications.table.status'), ''].map(h => (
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
      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete this preference for user "${confirmState.name}"?`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </div>
  );
}
