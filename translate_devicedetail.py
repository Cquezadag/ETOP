import re

filepath = 'd:/ETOP/client/src/pages/DeviceDetailPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useParams, useNavigate } from 'react-router-dom';", "import { useParams, useNavigate } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function DeviceDetailPage() {", "export default function DeviceDetailPage() {\n  const { t } = useTranslation();")
    content = content.replace("function TelemetryTab({", "function TelemetryTab({\n  const { t } = useTranslation();\n")
    content = content.replace("function CommandsTab({", "function CommandsTab({\n  const { t } = useTranslation();\n")
    
replacements = [
    (r">Back<", r">{t('device.back')}<"),
    (r">Edit<", r">{t('device.edit')}<"),
    (r">Overview<", r">{t('device.overview')}<"),
    (r">Commands<", r">{t('device.commands')}<"),
    (r">Schedule<", r">{t('device.schedule')}<"),
    (r">Recordings<", r">{t('device.recordings')}<"),
    (r">Device Information<", r">{t('device.information')}<"),
    (r">Device Name<", r">{t('device.name')}<"),
    (r">Manufacturer<", r">{t('devices.table.manufacturer')}<"),
    (r">Model<", r">{t('devices.table.model')}<"),
    (r">Serial Number<", r">{t('device.serial')}<"),
    (r">Location<", r">{t('devices.table.location')}<"),
    (r">Adapter<", r">{t('device.adapter')}<"),
    (r">Status<", r">{t('devices.status')}<"),
    (r">Last Seen<", r">{t('device.lastSeen')}<"),
    (r">Created At<", r">{t('device.createdAt')}<"),
    (r">Recent Telemetry<", r">{t('device.recentTelemetry')}<"),
    (r">Recent Commands<", r">{t('device.recentCommands')}<"),
    (r">No telemetry data yet\.<", r">{t('device.noTelemetry')}<"),
    (r">No recent commands\.<", r">{t('device.noCommands')}<"),
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DeviceDetailPage translated.")
