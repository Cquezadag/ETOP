import re

file_path = 'client/src/pages/DeviceDetailPage.tsx'

with open(file_path, 'r', encoding='utf-8') as f:
    content = f.read()

# Replace dark-mode specific colors with CSS variables
content = content.replace(\"'#c0c0e0'\", \"'var(--text-primary)'\")
content = content.replace(\"'#1e1e3a'\", \"'var(--border-color)'\")
content = content.replace(\"'#2a2a4a'\", \"'var(--border-hover)'\")
content = content.replace(\"'#60a5fa'\", \"'#3b82f6'\") # Use a slightly darker blue that works on both
content = content.replace(\"'#111122'\", \"'var(--bg-default)'\")
content = content.replace(\"'#1a1a2e'\", \"'var(--bg-paper)'\")
content = content.replace(\"'#fff'\", \"'#ffffff'\") # Standardize

with open(file_path, 'w', encoding='utf-8') as f:
    f.write(content)

print('Replaced colors successfully.')
