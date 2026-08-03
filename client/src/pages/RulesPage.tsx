import React, { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useRules, useCreateRule, useUpdateRule, useDeleteRule } from '../hooks/useRules';
import { AlertRule } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { ConfirmModal } from '../components/ConfirmModal';

const severityColors: Record<string, string> = {
  Critical: '#ef4444',
  High: '#f97316',
  Medium: '#eab308',
  Low: '#22c55e',
};

function RuleRow({ rule, onEdit, onDelete, canUpdate, canDelete }: { rule: AlertRule; onEdit: (r: AlertRule) => void; onDelete: (id: string, name: string) => void; canUpdate: boolean; canDelete: boolean }) {
  const { t } = useTranslation();
  return (
    <tr style={{ borderBottom: '1px solid var(--border-color)' }}>
      <td style={{ padding: '12px', fontSize: 13, color: 'var(--text-primary)' }}>{rule.ruleId}</td>
      <td style={{ padding: '12px', fontSize: 13, color: 'var(--text-primary)', fontWeight: 500 }}>{rule.name}</td>
      <td style={{ padding: '12px', fontSize: 13, color: 'var(--text-secondary)' }}>
        <div style={{ display: 'flex', flexDirection: 'column' }}>
          <span>{rule.streamName}</span>
          <span style={{ fontSize: 11 }}>{rule.metricName}</span>
        </div>
      </td>
      <td style={{ padding: '12px', fontSize: 13, color: 'var(--text-secondary)' }}>
        {rule.operator} {rule.threshold}
      </td>
      <td style={{ padding: '12px' }}>
        <span style={{
          padding: '4px 8px', borderRadius: 12, fontSize: 11, fontWeight: 600,
          background: rule.severity === 'Critical' ? '#fee2e2' : rule.severity === 'High' ? '#ffedd5' : rule.severity === 'Medium' ? '#fef3c7' : '#dcfce3',
          color: rule.severity === 'Critical' ? '#991b1b' : rule.severity === 'High' ? '#9a3412' : rule.severity === 'Medium' ? '#92400e' : '#166534'
        }}>
          {rule.severity}
        </span>
      </td>
      <td style={{ padding: '12px' }}>
        <span style={{
          padding: '4px 8px', borderRadius: 12, fontSize: 11, fontWeight: 600,
          background: rule.isActive ? '#dcfce3' : '#f1f5f9',
          color: rule.isActive ? '#166534' : '#64748b'
        }}>
          {rule.isActive ? 'Active' : 'Inactive'}
        </span>
      </td>
      <td style={{ padding: '12px', textAlign: 'right' }}>
        <div style={{ display: 'flex', gap: 6, justifyContent: 'flex-end' }}>
          {canUpdate && <button onClick={() => onEdit(rule)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: 'var(--text-secondary)', fontSize: 11, cursor: 'pointer' }}>{t("rules.edit")}</button>}
          {canDelete && <button onClick={() => onDelete(rule.id, rule.name)} style={{ padding: '4px 10px', borderRadius: 6, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: '#ef4444', fontSize: 11, cursor: 'pointer' }}>{t("rules.delete")}</button>}
        </div>
      </td>
    </tr>
  );
}

export default function RulesPage() {
  const { t } = useTranslation();
  const { hasPermission } = useAuth();
  const { data: rules, isLoading } = useRules();
  const createRule = useCreateRule();
  const updateRule = useUpdateRule();
  const deleteRule = useDeleteRule();
  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });
  const [editingRule, setEditingRule] = useState<AlertRule | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [form, setForm] = useState({
    ruleId: '', name: '', description: '', streamName: '', metricName: '',
    operator: 'LessThan', threshold: 0, severity: 'Medium',
    isActive: true, duration: "00:01:00", deviceType: null as string | null
  });
  const canCreate = hasPermission('alarm:create');
  const canUpdate = hasPermission('alarm:update');
  const canDelete = hasPermission('alarm:delete');

  const handleSubmit = async () => {
    if (editingRule) {
      await updateRule.mutateAsync({ id: editingRule.id, updates: form });
      setEditingRule(null);
    } else {
      await createRule.mutateAsync(form);
      setShowCreate(false);
    }
    setForm({ ruleId: '', name: '', description: '', streamName: '', metricName: '', operator: 'LessThan', threshold: 0, severity: 'Medium', isActive: true, duration: "00:01:00", deviceType: null });
  };

  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = async () => {
    if (confirmState.id) {
      await deleteRule.mutateAsync(confirmState.id);
      setConfirmState({ open: false, id: '', name: '' });
    }
  };

  if (isLoading) return <div style={{ color: 'var(--text-secondary)', padding: 24 }}>{t("rules.loading")}</div>;

  return (
    <div style={{ padding: 24, maxWidth: 1200 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
        <h1 style={{ fontSize: 22, fontWeight: 700, color: 'var(--text-primary)', margin: 0 }}>{t('rules.title')}</h1>
        {canCreate && (
          <button onClick={() => { setShowCreate(true); setEditingRule(null); }} style={{
            padding: '8px 16px', borderRadius: 8, background: '#3b82f6', border: 'none',
            color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer',
          }}>{t('rules.newRule')}</button>
        )}
      </div>

      {(showCreate || editingRule) && (
        <div style={{ background: 'var(--bg-paper)', borderRadius: 12, padding: 20, border: '1px solid var(--border-color)', marginBottom: 20 }}>
          <h3 style={{ color: 'var(--text-primary)', fontSize: 16, marginBottom: 16 }}>{editingRule ? 'Edit Rule' : 'Create Rule'}</h3>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 12 }}>
            {[
              { label: 'Rule ID', key: 'ruleId', type: 'text' },
              { label: 'Name', key: 'name', type: 'text' },
              { label: 'Description', key: 'description', type: 'text' },
              { label: 'Stream', key: 'streamName', type: 'text' },
              { label: 'Metric', key: 'metricName', type: 'text' },
              { label: 'Threshold', key: 'threshold', type: 'number' },
            ].map(({ label, key, type }) => (
              <div key={key}>
                <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>{label}</label>
                <input
                  type={type}
                  value={(form as any)[key]}
                  onChange={e => setForm({ ...form, [key]: type === 'number' ? parseFloat(e.target.value) : e.target.value })}
                  style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}
                />
              </div>
            ))}
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Operator</label>
              <select value={form.operator} onChange={e => setForm({ ...form, operator: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="LessThan">LessThan</option>
                <option value="GreaterThan">GreaterThan</option>
                <option value="Equals">Equals</option>
                <option value="NotEquals">NotEquals</option>
              </select>
            </div>
            <div>
              <label style={{ display: 'block', color: 'var(--text-secondary)', fontSize: 12, marginBottom: 4 }}>Severity</label>
              <select value={form.severity} onChange={e => setForm({ ...form, severity: e.target.value })}
                style={{ width: '100%', padding: '8px 12px', borderRadius: 6, background: 'var(--bg-default)', border: '1px solid var(--border-color)', color: 'var(--text-primary)', fontSize: 13 }}>
                <option value="Critical">Critical</option>
                <option value="High">High</option>
                <option value="Medium">Medium</option>
                <option value="Low">Low</option>
              </select>
            </div>
          </div>
          <div style={{ display: 'flex', gap: 8, marginTop: 16 }}>
            <button onClick={handleSubmit} style={{ padding: '8px 20px', borderRadius: 8, background: '#3b82f6', border: 'none', color: 'white', fontSize: 13, fontWeight: 600, cursor: 'pointer' }}>
              {editingRule ? 'Update' : 'Create'}
            </button>
            <button onClick={() => { setShowCreate(false); setEditingRule(null); }} style={{ padding: '8px 20px', borderRadius: 8, background: 'var(--bg-surface)', border: '1px solid var(--border-color)', color: 'var(--text-secondary)', fontSize: 13, cursor: 'pointer' }}>{t("rules.cancel")}</button>
          </div>
        </div>
      )}

      <div style={{ background: 'var(--bg-paper)', borderRadius: 12, border: '1px solid var(--border-color)', overflow: 'hidden' }}>
        <table style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr style={{ background: 'var(--bg-default)' }}>
              {['Rule ID', 'Name', 'Stream/Metric', 'Condition', 'Severity', 'Status', ''].map(h => (
                <th key={h} style={{ padding: '10px 12px', textAlign: 'left', color: 'var(--text-secondary)', fontSize: 12, fontWeight: 600 }}>{h}</th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rules?.map(rule => (
              <RuleRow key={rule.id} rule={rule} onEdit={setEditingRule} onDelete={handleDelete} canUpdate={canUpdate} canDelete={canDelete} />
            ))}
          </tbody>
        </table>
      </div>
      <ConfirmModal
        open={confirmState.open}
        title={t("rules.delete")}
        content={`Are you sure you want to delete rule "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("rules.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </div>
  );
}
