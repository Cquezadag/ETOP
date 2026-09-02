export interface DashboardSummary {
  totalDevices: number;
  onlineDevices: number;
  offlineDevices: number;
  warningDevices: number;
  maintenanceDevices: number;
  activeIncidents: number;
  latestTelemetry: TelemetrySummary[];
  recentEvents: RecentEvent[];
}

export interface TelemetrySummary {
  deviceId: string;
  streamName: string;
  metricName: string;
  latestValue: number;
  minValue: number;
  maxValue: number;
  averageValue: number;
  lastUpdated: string;
  dataPointCount: number;
}

export interface RecentEvent {
  id: string;
  eventType: string;
  deviceName: string;
  message: string;
  timestamp: string;
  severity: string;
}

export interface TelemetryDto {
  id: string;
  deviceId: string;
  streamName: string;
  metricName: string;
  unit: string;
  value: number;
  timestamp: string;
  validationStatus: string;
}

export interface Incident {
  id: string;
  tenantId: string;
  deviceId: string;
  title: string;
  description: string;
  severity: string;
  status: string;
  ruleId: string | null;
  createdAt: string;
  acknowledgedAt: string | null;
  resolvedAt: string | null;
  resolution: string | null;
}

export interface Device {
  id: string;
  tenantId: string;
  deviceName: string;
  serialNumber: string;
  model: string;
  firmwareVersion: string;
  manufacturer: string;
  status: string;
  deviceTypeId: string;
  description: string;
  deviceLocation: string;
  adapterId: string | null;
  lastSeenAt: string | null;
  createdAt: string;
}


export interface DeviceDetailsPageDto {
  device: DeviceDetail;
  recentTelemetry: TelemetryDto[];
  recentCommands: CommandHistory[];
  activeIncidents: Incident[];
  stats: any;
}

export interface DeviceDetail extends Device {
  capabilities: any;
  location: any;
  configuration: any;
  connectedAdapters: string[];
}

export interface CommandHistory {
  id: string;
  tenantId: string;
  deviceId: string;
  commandType: string;
  status: string;
  sentAt: string;
  startedAt: string | null;
  completedAt: string | null;
  resultOutput: string | null;
  errorMessage: string | null;
  errorCode: string | null;
  executionTime: { totalSeconds: number } | null;
}

export interface SendCommandResult {
  commandId: string;
  success: boolean;
  output: string | null;
  error: string | null;
  errorCode: string | null;
  duration: { totalSeconds: number } | null;
}

export interface AlertStats {
  totalActive: number;
  criticalCount: number;
  highCount: number;
  mediumCount: number;
  lowCount: number;
  acknowledgedCount: number;
  openCount: number;
}

export interface Alert {
  id: string;
  tenantId: string;
  deviceId: string;
  title: string;
  description: string;
  severity: string;
  status: string;
  ruleId: string | null;
  createdAt: string;
  acknowledgedAt: string | null;
  resolvedAt: string | null;
  resolution: string | null;
}

export interface AlertRule {
  id: string;
  tenantId: string | null;
  ruleId: string;
  name: string;
  description: string;
  streamName: string;
  metricName: string;
  operator: string;
  threshold: number;
  duration: string | null;
  severity: string;
  deviceType: string | null;
  isActive: boolean;
  isDefault: boolean;
}

export interface NotificationPreference {
  id: string;
  tenantId: string;
  ruleId: string | null;
  channel: string;
  recipient: string;
  isEnabled: boolean;
  severityFilter: string | null;
}

export interface ScheduledCall {
  id: string;
  tenantId: string;
  deviceId: string;
  phoneNumber: string;
  name: string;
  isEnabled: boolean;
  startDate: string;
  endDate: string;
  callDurationSeconds: number;
  restDurationSeconds: number;
  activeDays: string;
  dayStartTime: string | null;
  dayEndTime: string | null;
  lastCallAt: string | null;
  nextCallAt: string | null;
  totalCalls: number;
  totalCallMinutes: number;
  createdAt: string;
}

export interface CreateScheduleRequest {
  deviceId: string;
  phoneNumber: string;
  name: string;
  isEnabled: boolean;
  startDate: string;
  endDate: string;
  callDurationSeconds: number;
  restDurationSeconds: number;
  activeDays?: string;
  dayStartTime?: string | null;
  dayEndTime?: string | null;
  timezone?: string;
}

export interface UpdateScheduleRequest {
  phoneNumber: string;
  name: string;
  isEnabled: boolean;
  startDate: string;
  endDate: string;
  callDurationSeconds: number;
  restDurationSeconds: number;
  activeDays: string;
  dayStartTime: string | null;
  dayEndTime: string | null;
  timezone?: string;
}

export interface CallRecording {
  id: string;
  tenantId: string;
  deviceId: string;
  phoneNumber: string;
  direction: string;
  startedAt: string;
  endedAt: string | null;
  durationSeconds: number | null;
  status: string;
  asteriskChannel: string | null;
  asteriskUniqueId: string | null;
  recordingPath: string | null;
  fileSizeBytes: number;
  format: string;
  sampleRate: number;
  notes: string | null;
  callerInfo: string | null;
  createdAt: string;
}

export interface RecordingStats {
  totalRecordings: number;
  completedRecordings: number;
  totalDurationSeconds: number;
  totalSizeBytes: number;
  lastRecordingAt: string | null;
}

export interface UserDto {
  id: string;
  email: string;
  displayName: string;
  status: string;
  mfaEnabled: boolean;
  createdAt: string;
  lastLoginAt: string | null;
  roles: RoleDto[];
}

export interface RoleDto {
  id: string;
  name: string;
  description: string | null;
  permissions: string[];
}

export interface PermissionDto {
  name: string;
  description: string | null;
}

export interface PaginatedUsersResult {
  users: UserDto[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface MapConfiguration {
  provider: 'google-maps' | 'openstreetmap' | 'carto-dark';
  googleMapsApiKey?: string;
  defaultLat: number;
  defaultLng: number;
  defaultZoom: number;
  tileStyle: 'roadmap' | 'satellite' | 'terrain' | 'hybrid';
}

export interface ScheduledCallExecution {
  id: string;
  tenantId: string;
  deviceId: string;
  scheduledCallId: string;
  phoneNumber: string;
  scheduledAt: string;
  startedAt: string;
  completedAt: string | null;
  durationSeconds: number | null;
  status: string;
  asteriskChannel: string | null;
  recordingId: string | null;
  errorMessage: string | null;
  errorCode: string | null;
}

export interface ExecutionStats {
  totalExecutions: number;
  completed: number;
  failed: number;
  noAnswer: number;
  successRate: number;
  averageDurationSeconds: number;
  totalMinutes: number;
}
