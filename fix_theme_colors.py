import os
import re

directory = 'd:/ETOP/client/src'

replacements = {
    r'#1a1a2e': 'var(--bg-paper)',
    r'#1a1a3a': 'var(--bg-surface)',
    r'#0f0f23': 'var(--bg-default)',
    r'#2a2a4a': 'var(--border-color)',
    r'#3a3a5a': 'var(--border-hover)',
    r'#e0e0ff': 'var(--text-primary)',
    r'#8888aa': 'var(--text-secondary)',
    r'#ef444422': 'var(--error-bg)',
}

def process_file(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    
    new_content = content
    for pattern, replacement in replacements.items():
        # Match the hex codes with case insensitivity
        new_content = re.sub(pattern, replacement, new_content, flags=re.IGNORECASE)
    
    if new_content != content:
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(new_content)
        print(f"Updated: {filepath}")

for root, _, files in os.walk(directory):
    for file in files:
        if file.endswith('.tsx') or file.endswith('.ts') or file.endswith('.css'):
            process_file(os.path.join(root, file))

print("Done.")
