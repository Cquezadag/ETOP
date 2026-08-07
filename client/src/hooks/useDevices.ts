import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../api/client';

export function useDevices(search?: string, status?: string) {
  return useQuery({
    queryKey: ['devices', search, status],
    queryFn: () => api.getDevices(search, status),
  });
}

export function useDevice(id: string) {
  return useQuery({
    queryKey: ['devices', id],
    queryFn: () => api.getDeviceById(id),
    enabled: !!id,
  });
}

export function useCreateDevice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: api.createDevice,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['devices'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
  });
}

export function useUpdateDevice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, ...data }: { id: string; deviceName: string; serialNumber: string; model: string; manufacturer: string; deviceTypeId: string; description?: string; location?: string; status?: string }) =>
      api.updateDevice(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['devices'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
  });
}

export function useDeleteDevice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: api.deleteDevice,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['devices'] });
      queryClient.invalidateQueries({ queryKey: ['dashboard'] });
    },
  });
}

export function useAssignDevice() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, tenantId }: { id: string; tenantId: string }) => api.assignDevice(id, tenantId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['devices'] });
    }
  });
}
export function useActiveCall(deviceId: string) {
  return useQuery({
    queryKey: ['activeCall', deviceId],
    queryFn: () => api.getActiveCall(deviceId),
    enabled: !!deviceId,
    refetchInterval: 3000,
  });
}

export function useGlobalActiveCall() {
  return useQuery({
    queryKey: ['globalActiveCall'],
    queryFn: () => api.getGlobalActiveCall(),
    refetchInterval: 3000,
  });
}
