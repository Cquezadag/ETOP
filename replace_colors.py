import re

with open('client/src/pages/DeviceDetailPage.tsx', 'r', encoding='utf-8') as f:
    content = f.read()

# Replace hardcoded colors with CSS variables
replacements = {
    "'#1a1a2e'": "'var(--bg-paper)'",
    "'#1a1a3a'": "'var(--bg-surface)'",
    "'#2a2a4a'": "'var(--border-color)'",
    "'#0f0f23'": "'var(--bg-default)'",
    "'#3a3a5a'": "'var(--border-hover)'",
    "'#8888aa'": "'var(--text-secondary)'",
    "'#e0e0ff'": "'var(--text-primary)'",
    "'#22c55e22'": "'var(--success-bg)'",
    "'#eab30822'": "'var(--warning-bg)'",
    "'#ef444422'": "'var(--error-bg)'",
    "'#8888aa22'": "'var(--disabled-bg)'"
}

for old, new in replacements.items():
    content = content.replace(old, new)

with open('client/src/pages/DeviceDetailPage.tsx', 'w', encoding='utf-8') as f:
    f.write(content)
