import re

filepath = 'd:/ETOP/client/src/pages/DashboardPage.tsx'

with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# Add import
if "useTranslation" not in content:
    content = content.replace("import { useNavigate } from 'react-router-dom';", "import { useNavigate } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

# Add hook
if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function DashboardPage() {", "export default function DashboardPage() {\n  const { t } = useTranslation();")
    content = content.replace("function SignalBar({ rssi }: { rssi: number }) {", "function SignalBar({ rssi }: { rssi: number }) {\n  const { t } = useTranslation();")

# Replace strings
replacements = [
    (r">NOC Dashboard<", r">{t('dashboard.title')}<"),
    (r'label="Total Devices"', r'label={t("dashboard.totalDevices")}'),
    (r'label="Online"', r'label={t("dashboard.online")}'),
    (r'label="Warning"', r'label={t("dashboard.warning")}'),
    (r'label="Offline"', r'label={t("dashboard.offline")}'),
    (r'label="Maintenance"', r'label={t("dashboard.maintenance")}'),
    (r'>Active Alerts<', r'>{t("dashboard.activeAlerts")}<'),
    (r'\{stats\.totalActive\} active', r'{stats.totalActive} {t("dashboard.active")}'),
    (r'label="Critical"', r'label={t("dashboard.levels.critical")}'),
    (r'label="High"', r'label={t("dashboard.levels.high")}'),
    (r'label="Medium"', r'label={t("dashboard.levels.medium")}'),
    (r'label="Low"', r'label={t("dashboard.levels.low")}'),
    (r'>\s*No active alerts\. All systems operational\.\s*<', r'>{t("dashboard.noActiveAlerts")}<'),
    (r'>Device<', r'>{t("dashboard.actions.device")}<'),
    (r'>Ack<', r'>{t("dashboard.actions.ack")}<'),
    (r'>Resolve<', r'>{t("dashboard.actions.resolve")}<'),
    (r'>Signal Quality<', r'>{t("dashboard.signalQuality")}<'),
    (r'>\s*No signal data available\s*<', r'>{t("dashboard.noSignalData")}<'),
    (r'>Recent Events<', r'>{t("dashboard.recentEvents")}<'),
    (r"const level = rssi >= 20 \? 'Excellent' : rssi >= 15 \? 'Good' : rssi >= 10 \? 'Fair' : rssi >= 5 \? 'Poor' : 'No Signal';", r"const level = rssi >= 20 ? t('dashboard.levels.excellent') : rssi >= 15 ? t('dashboard.levels.good') : rssi >= 10 ? t('dashboard.levels.fair') : rssi >= 5 ? t('dashboard.levels.poor') : t('dashboard.levels.noSignal');")
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DashboardPage translated.")
