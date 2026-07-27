# Chapter 20 — Frontend Architecture

## 20.1 Technology Stack

| Technology | Version | Purpose |
|-----------|---------|---------|
| **React** | 18.x | UI framework |
| **TypeScript** | 5.x | Type safety |
| **Vite** | 5.x | Build tool |
| **TanStack Query** | 5.x | Server state management |
| **Zustand** | 4.x | Client state management |
| **React Router** | 6.x | Routing |
| **Tailwind CSS** | 3.x | Utility-first styling |
| **Shadcn/ui** | latest | Component library |
| **Recharts** | 2.x | Charting |
| **Leaflet** | 1.x | Maps |
| **i18next** | 23.x | Internationalization |
| **React Hook Form** | 7.x | Form management |
| **Zod** | 3.x | Schema validation |

## 20.2 Module Structure

```
src/
├── app/                              # Application shell
│   ├── App.tsx                       # Root component
│   ├── routes.tsx                    # Route definitions
│   ├── providers.tsx                 # Context providers
│   └── layout/                       # Layout components
│       ├── MainLayout.tsx
│       ├── Sidebar.tsx
│       ├── Header.tsx
│       └── Breadcrumb.tsx
│
├── modules/                          # Feature modules (mirrors backend)
│   ├── iam/
│   │   ├── pages/
│   │   ├── components/
│   │   ├── hooks/
│   │   ├── api/
│   │   └── types.ts
│   ├── devices/
│   ├── telemetry/
│   ├── alarms/
│   ├── commands/
│   ├── incidents/
│   ├── automation/
│   ├── maps/
│   ├── notifications/
│   ├── reports/
│   ├── digital-twin/
│   ├── configuration/
│   └── ai/
│
├── shared/                           # Shared utilities
│   ├── components/                   # Reusable UI components
│   │   ├── ui/                       # Base components (Button, Card, etc.)
│   │   ├── layout/                   # Layout components
│   │   ├── charts/                   # Chart components
│   │   ├── maps/                     # Map components
│   │   └── forms/                    # Form components
│   ├── hooks/                        # Shared hooks
│   ├── utils/                        # Utility functions
│   ├── api/                          # API client
│   ├── i18n/                         # Translations
│   └── types/                        # Shared types
│
├── design-system/                    # Design system
│   ├── tokens/                       # Design tokens
│   │   ├── colors.ts
│   │   ├── typography.ts
│   │   ├── spacing.ts
│   │   └── shadows.ts
│   ├── themes/                       # Theme definitions
│   │   ├── default.ts
│   │   ├── dark.ts
│   │   └── tenant.ts
│   └── components/                   # Design system components
│
└── widget-framework/                 # Dashboard widget system
    ├── WidgetRegistry.ts
    ├── WidgetWrapper.tsx
    └── widgets/
        ├── DeviceStatusWidget.tsx
        ├── AlarmSummaryWidget.tsx
        ├── TelemetryChartWidget.tsx
        ├── MapWidget.tsx
        └── CustomWidget.tsx
```

## 20.3 Design System

### Design Tokens

```typescript
// tokens/colors.ts
export const colors = {
  primary: {
    50: '#EFF6FF',
    100: '#DBEAFE',
    200: '#BFDBFE',
    300: '#93C5FD',
    400: '#60A5FA',
    500: '#3B82F6',
    600: '#2563EB',
    700: '#1D4ED8',
    800: '#1E40AF',
    900: '#1E3A8A',
  },
  status: {
    online: '#22C55E',
    offline: '#EF4444',
    degraded: '#F59E0B',
    maintenance: '#8B5CF6',
  },
  severity: {
    critical: '#EF4444',
    major: '#F97316',
    minor: '#F59E0B',
    warning: '#EAB308',
    info: '#3B82F6',
  },
} as const;
```

### Theme Engine

```typescript
// themes/default.ts
export const defaultTheme = {
  name: 'default',
  colors: {
    background: '#FFFFFF',
    foreground: '#0F172A',
    card: '#FFFFFF',
    cardForeground: '#0F172A',
    primary: '#1E40AF',
    primaryForeground: '#FFFFFF',
    secondary: '#F1F5F9',
    secondaryForeground: '#0F172A',
    muted: '#F1F5F9',
    mutedForeground: '#64748B',
    accent: '#F1F5F9',
    accentForeground: '#0F172A',
    destructive: '#EF4444',
    destructiveForeground: '#FFFFFF',
    border: '#E2E8F0',
    input: '#E2E8F0',
    ring: '#3B82F6',
  },
  radius: '0.5rem',
  fonts: {
    sans: 'Inter, system-ui, sans-serif',
    mono: 'JetBrains Mono, monospace',
  },
};

// Tenant branding override
export function resolveTheme(tenantBranding?: TenantBranding): Theme {
  if (!tenantBranding) return defaultTheme;
  
  return {
    ...defaultTheme,
    name: 'tenant',
    colors: {
      ...defaultTheme.colors,
      primary: tenantBranding.primaryColor || defaultTheme.colors.primary,
      // ... other overrides
    },
  };
}
```

## 20.4 Widget Framework

### Widget Interface

```typescript
interface WidgetDefinition {
  id: string;
  name: string;
  description: string;
  icon: string;
  category: 'device' | 'alarm' | 'telemetry' | 'map' | 'report' | 'custom';
  defaultSize: { w: number; h: number };
  minSize: { w: number; h: number };
  maxSize: { w: number; h: number };
  component: React.ComponentType<WidgetProps>;
  configSchema?: ZodSchema;
}

interface WidgetProps {
  widgetId: string;
  config: Record<string, unknown>;
  onConfigChange: (config: Record<string, unknown>) => void;
  tenantId: string;
  refreshInterval?: number;
}

// Widget registration
const widgetRegistry = new Map<string, WidgetDefinition>();

widgetRegistry.register({
  id: 'device-status',
  name: 'Device Status',
  description: 'Shows device online/offline status',
  icon: 'Server',
  category: 'device',
  defaultSize: { w: 4, h: 3 },
  minSize: { w: 2, h: 2 },
  maxSize: { w: 8, h: 6 },
  component: DeviceStatusWidget,
  configSchema: z.object({
    deviceFilter: z.string().optional(),
    showChart: z.boolean().default(true),
  }),
});
```

## 20.5 Dashboard Builder

```typescript
// Dashboard configuration
interface Dashboard {
  id: string;
  name: string;
  description?: string;
  isDefault: boolean;
  isShared: boolean;
  layout: GridLayout[];
  widgets: WidgetInstance[];
  refreshInterval: number;
  createdAt: string;
  updatedAt: string;
}

interface WidgetInstance {
  id: string;
  widgetType: string;
  config: Record<string, unknown>;
  position: { x: number; y: number };
  size: { w: number; h: number };
}

// Dashboard API
interface DashboardService {
  listDashboards(): Promise<Dashboard[]>;
  getDashboard(id: string): Promise<Dashboard>;
  createDashboard(dashboard: CreateDashboardInput): Promise<Dashboard>;
  updateDashboard(id: string, dashboard: UpdateDashboardInput): Promise<Dashboard>;
  deleteDashboard(id: string): Promise<void>;
  cloneDashboard(id: string, name: string): Promise<Dashboard>;
}
```

## 20.6 API Client

```typescript
// api/client.ts
import { QueryClient } from '@tanstack/query-query';

const apiClient = {
  async request<T>(method: string, path: string, data?: unknown): Promise<T> {
    const response = await fetch(`/api/v1${path}`, {
      method,
      headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${getToken()}`,
        'X-Tenant-Id': getTenantId(),
        'X-Correlation-Id': generateCorrelationId(),
      },
      body: data ? JSON.stringify(data) : undefined,
    });
    
    if (!response.ok) {
      const error = await response.json();
      throw new ApiError(error.code, error.message, error.details);
    }
    
    return response.json();
  },
  
  get: <T>(path: string) => apiClient.request<T>('GET', path),
  post: <T>(path: string, data: unknown) => apiClient.request<T>('POST', path, data),
  patch: <T>(path: string, data: unknown) => apiClient.request<T>('PATCH', path, data),
  delete: <T>(path: string) => apiClient.request<T>('DELETE', path),
};

// Query hooks
export function useDevices(filter?: DeviceFilter) {
  return useQuery({
    queryKey: ['devices', filter],
    queryFn: () => apiClient.get<Device[]>('/devices?' + new URLSearchParams(filter as any)),
    staleTime: 30_000,
  });
}

export function useDevice(id: string) {
  return useQuery({
    queryKey: ['devices', id],
    queryFn: () => apiClient.get<Device>(`/devices/${id}`),
  });
}

export function useRegisterDevice() {
  const queryClient = useQueryClient();
  
  return useMutation({
    mutationFn: (data: RegisterDeviceInput) => apiClient.post<Device>('/devices', data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['devices'] });
    },
  });
}
```

## 20.7 WebSocket Integration

```typescript
// hooks/useWebSocket.ts
export function useWebSocket(channel: string, onMessage: (data: any) => void) {
  useEffect(() => {
    const ws = new WebSocket(`wss://api.etop.io/ws?token=${getToken()}&channel=${channel}`);
    
    ws.onmessage = (event) => {
      const data = JSON.parse(event.data);
      onMessage(data);
    };
    
    ws.onerror = (error) => {
      console.error('WebSocket error:', error);
    };
    
    ws.onclose = () => {
      // Auto-reconnect with exponential backoff
      setTimeout(() => reconnect(), 1000);
    };
    
    return () => ws.close();
  }, [channel]);
}

// Usage in component
function DeviceStatusWidget({ deviceId }: { deviceId: string }) {
  const [status, setStatus] = useState<DeviceStatus>('unknown');
  
  useWebSocket(`devices:${deviceId}`, (data) => {
    if (data.type === 'status_change') {
      setStatus(data.newStatus);
    }
  });
  
  return <StatusBadge status={status} />;
}
```
