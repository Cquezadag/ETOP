import re

filepath = 'd:/ETOP/client/src/api/types.ts'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

new_type = """
export interface DeviceDetailsPageDto {
  device: DeviceDetail;
  recentTelemetry: TelemetryDto[];
  recentCommands: CommandHistory[];
  activeIncidents: Incident[];
  stats: any;
}

export interface DeviceDetail extends Device {"""

content = content.replace("export interface DeviceDetail extends Device {", new_type)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

client_path = 'd:/ETOP/client/src/api/client.ts'
with open(client_path, 'r', encoding='utf-8') as f:
    client_content = f.read()

client_content = client_content.replace("fetchJson<DeviceDetail>(`/devices/${id}`)", "fetchJson<any>(`/devices/${id}`)")

with open(client_path, 'w', encoding='utf-8') as f:
    f.write(client_content)

print("Type fixed.")
