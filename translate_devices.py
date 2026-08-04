import re

filepath = 'd:/ETOP/client/src/pages/DevicesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useNavigate } from 'react-router-dom';", "import { useNavigate } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function DevicesPage() {", "export default function DevicesPage() {\n  const { t } = useTranslation();")
    content = content.replace("function getStatusColor(", "function getStatusColor(") # No need to translate colors in this func

replacements = [
    (r">Devices<", r">{t('devices.title')}<"),
    (r">New Device<", r">{t('devices.newDevice')}<"),
    (r'label="Search devices..."', r'label={t("devices.search")}'),
    (r'label="Status"', r'label={t("devices.status")}'),
    (r'>All Status<', r'>{t("devices.allStatus")}<'),
    (r'>Online<', r'>{t("dashboard.online")}<'),
    (r'>Offline<', r'>{t("dashboard.offline")}<'),
    (r'>Degraded<', r'>{t("dashboard.warning")}<'), # Map Degraded to warning
    (r'>Maintenance<', r'>{t("dashboard.maintenance")}<'),
    (r'>Decommissioned<', r'>{t("dashboard.levels.critical")}<'), # Decommissioned maps to Critical
    (r'>Error loading devices<', r'>{t("devices.loadingError")}<'),
    (r'>Name<', r'>{t("devices.table.name")}<'),
    (r'>Type<', r'>{t("devices.table.type")}<'),
    (r'>Manufacturer<', r'>{t("devices.table.manufacturer")}<'),
    (r'>Model<', r'>{t("devices.table.model")}<'),
    (r'>Location<', r'>{t("devices.table.location")}<'),
    (r'>Actions<', r'>{t("devices.table.actions")}<'),
    (r'>\s*No devices found\. Create your first device to get started\.\s*<', r'>{t("devices.noDevices")}<'),
    (r'>View<', r'>{t("devices.view")}<'),
    (r'>Edit<', r'>{t("devices.edit")}<'),
    (r'>Delete<', r'>{t("devices.delete")}<'),
    (r'label=\{device\.status\}', r'label={t(`dashboard.${device.status.toLowerCase()}`, device.status)}') # Will fix status translations later if needed, actually let's just do standard mapping:
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

# Specific fixes for status dropdown and chip
content = content.replace('<MenuItem value="Degraded">Degraded</MenuItem>', '<MenuItem value="Degraded">{t("dashboard.warning")}</MenuItem>')
content = content.replace('<MenuItem value="Decommissioned">Decommissioned</MenuItem>', '<MenuItem value="Decommissioned">{t("dashboard.levels.critical")}</MenuItem>')

# Fix chip label
content = content.replace('label={device.status}', 'label={device.status === "Online" ? t("dashboard.online") : device.status === "Offline" ? t("dashboard.offline") : device.status === "Degraded" ? t("dashboard.warning") : device.status === "Maintenance" ? t("dashboard.maintenance") : device.status === "Decommissioned" ? t("dashboard.levels.critical") : device.status}')

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DevicesPage translated.")
