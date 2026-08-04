import re

file_path = 'client/src/pages/DeviceDetailPage.tsx'

with open(file_path, 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Add imports
content = content.replace(
    \"import React, { useState, useEffect, useRef } from 'react';\",
    \"import React, { useState, useEffect, useRef } from 'react';\nimport { useTranslation } from 'react-i18next';\nimport Softphone from '../components/Softphone';\"
)

# 2. Add useTranslation hook inside the component
content = content.replace(
    \"export default function DeviceDetailPage() {\",
    \"export default function DeviceDetailPage() {\n  const { t } = useTranslation();\"
)

# 3. Replace text strings with t()
content = content.replace(\"&larr; Back\", \"&larr; {t('device.back')}\")
content = content.replace(\">Edit<\", \">{t('device.edit')}<\")
content = content.replace(\">Delete<\", \">{t('device.delete')}<\")

content = content.replace(\">Overview<\", \">{t('device.overview')}<\")
content = content.replace(\">Commands<\", \">{t('device.commands')}<\")
content = content.replace(\">Schedule<\", \">{t('device.schedule')}<\")
content = content.replace(\">Recordings<\", \">{t('device.recordings')}<\")

content = content.replace(\">Device Information<\", \">{t('device.information')}<\")
content = content.replace(\"label=\\\"Device Name\\\"\", \"label={t('device.name')}\")
content = content.replace(\"label=\\\"Serial Number\\\"\", \"label={t('device.serial')}\")
content = content.replace(\"label=\\\"Adapter\\\"\", \"label={t('device.adapter')}\")
content = content.replace(\"label=\\\"Last Seen\\\"\", \"label={t('device.lastSeen')}\")
content = content.replace(\"label=\\\"Created At\\\"\", \"label={t('device.createdAt')}\")

content = content.replace(\">Recent Telemetry<\", \">{t('device.recentTelemetry')}<\")
content = content.replace(\">No telemetry data yet.<\", \">{t('device.noTelemetry')}<\")
content = content.replace(\">Recent Commands<\", \">{t('device.recentCommands')}<\")
content = content.replace(\">No recent commands.<\", \">{t('device.noCommands')}<\")

content = content.replace(\">Enter number<\", \">{t('dialer.enterNumber')}<\")
content = content.replace(\">Free Inmarsat<\", \">{t('dialer.freeInmarsat')}<\")
content = content.replace(\">Voicemail<\", \">{t('dialer.voicemail')}<\")
content = content.replace(\">Call<\", \">{t('dialer.call')}<\")
content = content.replace(\">Clear<\", \">{t('dialer.clear')}<\")
content = content.replace(\">Del<\", \">{t('dialer.del')}<\")

# 4. Restructure Dialer and add Softphone
old_dialer_start = \"\"\"        {/* Dialer */}\"\"\"
new_dialer = \"\"\"        {/* Left: Dialer, Right: Softphone */}
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(320px, 1fr))', gap: 24, marginBottom: 24 }}>
          {/* Dialer */}
\"\"\"
content = content.replace(old_dialer_start, new_dialer)

# Find the end of the dialer div
# The dialer ends right before "        {/* Stats Row */}"
old_stats_start = \"\"\"        {/* Stats Row */}\"\"\"
new_stats = \"\"\"          {/* Softphone for Monitoring */}
          <div>
            <Softphone />
          </div>
        </div>

        {/* Stats Row */}\"\"\"
content = content.replace(old_stats_start, new_stats)

with open(file_path, 'w', encoding='utf-8') as f:
    f.write(content)

print('Updated DeviceDetailPage successfully.')
