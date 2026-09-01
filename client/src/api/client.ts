import { DashboardSummary, TelemetryDto, Incident, Device, DeviceDetail, CommandHistory, SendCommandResult, AlertStats, Alert, AlertRule, NotificationPreference, ScheduledCall, CreateScheduleRequest, UpdateScheduleRequest, CallRecording, RecordingStats, UserDto, RoleDto, PaginatedUsersResult, PermissionDto, ScheduledCallExecution, ExecutionStats, MapConfiguration } from './types';

const API_BASE = '/api';

// Parse timestamp from PostgreSQL (handles +00, Z, or no suffix)
export function parseTimestamp(ts: string): Date {
  if (!ts) return new Date();
  // If already has Z or timezone offset, use as-is
  if (ts.includes('Z') || ts.includes('+') || ts.includes('-', 10)) {
    return new Date(ts);
  }
  // Add Z suffix for UTC
  return new Date(ts + 'Z');
}

function getAuthToken(): string | null {
  return localStorage.getItem('etop_token');
}

async function fetchJson<T>(url: string, options?: RequestInit): Promise<T> {
  const token = getAuthToken();
  const headers: Record<string, string> = { 'Content-Type': 'application/json' };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE}${url}`, { ...options, headers: { ...headers, ...options?.headers } });
  if (response.status === 401) {
    localStorage.removeItem('etop_token');
    window.location.reload();
    throw new Error('Unauthorized');
  }
  if (!response.ok) {
    const body = await response.json().catch(() => null);
    throw new Error(body?.error?.message || `API error: ${response.status}`);
  }
  if (response.status === 204) return undefined as T;
  const text = await response.text();
  if (!text) return undefined as T;
  return JSON.parse(text);
}

async function postJson<T>(url: string, body: any): Promise<T> {
  return fetchJson<T>(url, { method: 'POST', body: JSON.stringify(body) });
}

async function putJson<T>(url: string, body: any): Promise<T> {
  return fetchJson<T>(url, { method: 'PUT', body: JSON.stringify(body) });
}

async function deleteJson(url: string): Promise<void> {
  await fetchJson<void>(url, { method: 'DELETE' });
}

export const api = {
  getDashboardSummary: () =>
    fetchJson<DashboardSummary>('/dashboard/summary'),

  getTelemetry: (deviceId: string, streamName?: string) => {
    const params = new URLSearchParams({ deviceId });
    if (streamName) params.append('streamName', streamName);
    return fetchJson<TelemetryDto[]>(`/telemetry?${params}`);
  },

  getLatestTelemetry: (deviceId: string) =>
    fetchJson<TelemetryDto[]>(`/telemetry/latest?deviceId=${deviceId}`),

  getActiveIncidents: () =>
    fetchJson<Incident[]>('/dashboard/incidents'),

  getHourlyActivity: () =>
    fetchJson<{ Hour: string; Count: number }[]>('/dashboard/activity'),

  getDeviceTelemetrySummary: (deviceId: string) =>
    fetchJson<any[]>(`/dashboard/telemetry/${deviceId}`),

  // Device CRUD
  getDevices: (search?: string, status?: string) => {
    const params = new URLSearchParams();
    if (search) params.append('search', search);
    if (status) params.append('status', status);
    const qs = params.toString();
    return fetchJson<Device[]>(`/devices${qs ? `?${qs}` : ''}`);
  },

  getDeviceById: (id: string) =>
    fetchJson<any>(`/devices/${id}`),

  getDeviceDetails: (id: string) =>
    fetchJson<any>(`/devices/${id}`),

  createDevice: (device: {
    tenantId?: string;
    deviceName: string;
    serialNumber: string;
    model: string;
    manufacturer: string;
    deviceTypeId: string;
    description?: string;
    location?: string;
  }) => {
    // Mapping frontend tenantId to backend TargetTenantId
    const payload = { ...device, targetTenantId: device.tenantId };
    return postJson<{ id: string }>('/devices', payload);
  },

  updateDevice: (id: string, device: {
    deviceName: string;
    serialNumber: string;
    model: string;
    manufacturer: string;
    deviceTypeId: string;
    description?: string;
    location?: string;
    status?: string;
  }) => putJson(`/devices/${id}`, { deviceId: id, ...device }),

  assignDevice: (id: string, targetTenantId: string) =>
    putJson(`/devices/${id}/assign`, { targetTenantId }),

  deleteDevice: (id: string) =>
    deleteJson(`/devices/${id}`),

  // Polling Config
  getPollingConfig: () =>
    fetchJson<any>('/devices/polling-config'),

  updatePollingConfig: (config: any) =>
    putJson<any>('/devices/polling-config', config),

  // Commands
  getDeviceCommands: (deviceId: string, limit?: number, status?: string) => {
    const params = new URLSearchParams();
    if (limit) params.append('limit', limit.toString());
    if (status) params.append('status', status);
    const qs = params.toString();
    return fetchJson<CommandHistory[]>(`/devices/${deviceId}/commands${qs ? `?${qs}` : ''}`);
  },

  getGlobalActiveCall: () =>
    fetchJson<{ deviceId: string | null; isActive: boolean; channel: string | null; phoneNumber: string | null; startedAt: string | null; elapsedSeconds?: number }>(
      `/devices/global-active-call`
    ),

  getActiveCall: (deviceId: string) =>
    fetchJson<{ deviceId: string; isActive: boolean; channel: string | null; phoneNumber: string | null; startedAt: string | null; elapsedSeconds?: number }>(
      `/devices/${deviceId}/active-call`
    ),

  sendCommand: (deviceId: string, commandType: string, parameters?: Record<string, any>) =>
    postJson<SendCommandResult>(`/devices/${deviceId}/commands`, { commandType, parameters }),

  // Alerts
  getActiveAlerts: () =>
    fetchJson<Alert[]>('/alerts'),

  getAlertStats: () =>
    fetchJson<AlertStats>('/alerts/stats'),

  getAlert: (id: string) =>
    fetchJson<Alert>(`/alerts/${id}`),

  acknowledgeAlert: (id: string) =>
    putJson(`/alerts/${id}/acknowledge`, {}),

  resolveAlert: (id: string, resolution?: string) =>
    putJson(`/alerts/${id}/resolve`, { resolution }),

  // Rules
  getRules: (includeDefaults = true) =>
    fetchJson<AlertRule[]>(`/rules?includeDefaults=${includeDefaults}`),

  getDefaultRules: () =>
    fetchJson<AlertRule[]>('/rules/defaults'),

  getRule: (id: string) =>
    fetchJson<AlertRule>(`/rules/${id}`),

  createRule: (rule: Omit<AlertRule, 'id' | 'tenantId' | 'isDefault'>) =>
    postJson<AlertRule>('/rules', rule),

  updateRule: (id: string, updates: Partial<AlertRule>) =>
    putJson<AlertRule>(`/rules/${id}`, updates),

  deleteRule: (id: string) =>
    deleteJson(`/rules/${id}`),

  // Notification Preferences
  getNotificationPreferences: () =>
    fetchJson<NotificationPreference[]>('/notification-preferences'),

  getNotificationPreference: (id: string) =>
    fetchJson<NotificationPreference>(`/notification-preferences/${id}`),

  createNotificationPreference: (pref: Omit<NotificationPreference, 'id' | 'tenantId'>) =>
    postJson<NotificationPreference>('/notification-preferences', pref),

  updateNotificationPreference: (id: string, updates: Partial<NotificationPreference>) =>
    putJson<NotificationPreference>(`/notification-preferences/${id}`, updates),

  deleteNotificationPreference: (id: string) =>
    deleteJson(`/notification-preferences/${id}`),

  // Scheduling
  getSchedules: (deviceId: string) =>
    fetchJson<ScheduledCall[]>(`/scheduling/device/${deviceId}`),

  getSchedule: (id: string) =>
    fetchJson<ScheduledCall>(`/scheduling/${id}`),

  createSchedule: (schedule: CreateScheduleRequest) =>
    postJson<ScheduledCall>('/scheduling', schedule),

  updateSchedule: (id: string, schedule: UpdateScheduleRequest) =>
    putJson<ScheduledCall>(`/scheduling/${id}`, schedule),

  deleteSchedule: (id: string) =>
    deleteJson(`/scheduling/${id}`),

  toggleSchedule: (id: string) =>
    postJson<ScheduledCall>(`/scheduling/${id}/toggle`, {}),

  getScheduleExecutions: (id: string, limit = 50) =>
    fetchJson<ScheduledCallExecution[]>(`/scheduling/${id}/executions?limit=${limit}`),

  getScheduleStats: (id: string) =>
    fetchJson<ExecutionStats>(`/scheduling/${id}/stats`),

  // Recordings
  getRecordings: (deviceId: string) =>
    fetchJson<CallRecording[]>(`/recordings/device/${deviceId}`),

  getRecording: (id: string) =>
    fetchJson<CallRecording>(`/recordings/${id}`),

  getRecordingAudioUrl: (id: string) => {
    const token = getAuthToken();
    return `${API_BASE}/recordings/${id}/audio${token ? `/${token}` : ''}`;
  },

  getRecordingDownloadUrl: (id: string) => {
    const token = getAuthToken();
    return `${API_BASE}/recordings/${id}/download${token ? `?token=${token}` : ''}`;
  },

  deleteRecording: (id: string) =>
    deleteJson(`/recordings/${id}`),

  getRecordingStats: (deviceId: string) =>
    fetchJson<RecordingStats>(`/recordings/stats/${deviceId}`),

  login: async (email: string, password: string) => {
    const response = await fetch(`${API_BASE}/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email, password }),
    });
    if (!response.ok) throw new Error('Invalid credentials');
    return response.json();
  },

  // Users
  getUsers: (page = 1, pageSize = 20, search?: string) => {
    const params = new URLSearchParams({ page: page.toString(), pageSize: pageSize.toString() });
    if (search) params.append('search', search);
    return fetchJson<PaginatedUsersResult>(`/users?${params}`);
  },

  getUserById: (id: string) =>
    fetchJson<UserDto>(`/users/${id}`),

  createUser: (data: { email: string; displayName: string; password: string; roleIds: string[] }) =>
    postJson<{ id: string }>('/users', data),

  updateUserRoles: (id: string, roleIds: string[]) =>
    putJson(`/users/${id}/roles`, { userId: id, roleIds }),

  activateUser: (id: string) =>
    putJson(`/users/${id}/activate`, {}),

  deactivateUser: (id: string) =>
    putJson(`/users/${id}/deactivate`, {}),

  changePassword: (id: string, newPassword: string) =>
    putJson(`/users/${id}/password`, { userId: id, newPassword }),

  // Roles
  getRoles: () =>
    fetchJson<RoleDto[]>('/roles'),

  createRole: (data: { name: string; description?: string }) =>
    postJson<{ id: string }>('/roles', data),

  getPermissions: () =>
    fetchJson<PermissionDto[]>('/roles/permissions'),

  updateRolePermissions: (roleId: string, permissions: string[]) =>
    putJson(`/roles/${roleId}/permissions`, { permissions }),

  // Map Settings
  getMapSettings: () =>
    fetchJson<MapConfiguration>('/map-settings'),

  updateMapSettings: (config: MapConfiguration) =>
    putJson<{ message: string }>('/map-settings', config),

  testMapApiKey: (apiKey: string) =>
    postJson<{ valid: boolean; message: string }>('/map-settings/test', { apiKey }),
};
