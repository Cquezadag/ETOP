import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';

export function useDashboardSummary() {
  return useQuery({
    queryKey: ['dashboard', 'summary'],
    queryFn: () => api.getDashboardSummary(),
    refetchInterval: 10000,
  });
}

export function useTelemetry(deviceId: string) {
  return useQuery({
    queryKey: ['telemetry', deviceId],
    queryFn: () => api.getLatestTelemetry(deviceId),
    enabled: !!deviceId,
    refetchInterval: 15000,
  });
}

export function useActiveIncidents() {
  return useQuery({
    queryKey: ['incidents', 'active'],
    queryFn: () => api.getActiveIncidents(),
    refetchInterval: 10000,
  });
}

export function useDeviceDetails(id: string) {
  return useQuery({
    queryKey: ['devices', 'details', id],
    queryFn: () => api.getDeviceDetails(id),
    enabled: !!id,
    refetchInterval: 5000,
  });
}

export function useHourlyActivity() {
  return useQuery({
    queryKey: ['dashboard', 'activity'],
    queryFn: () => api.getHourlyActivity(),
    refetchInterval: 60000,
  });
}

export function useAlerts() {
  return useQuery({
    queryKey: ['alerts', 'active'],
    queryFn: () => api.getActiveAlerts(),
    refetchInterval: 10000,
  });
}

export function useAlertStats() {
  return useQuery({
    queryKey: ['alerts', 'stats'],
    queryFn: () => api.getAlertStats(),
    refetchInterval: 10000,
  });
}

export function useAcknowledgeAlert() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.acknowledgeAlert(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['alerts'] });
    },
  });
}

export function useResolveAlert() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, resolution }: { id: string; resolution?: string }) =>
      api.resolveAlert(id, resolution),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['alerts'] });
    },
  });
}
