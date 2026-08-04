import re

with open('client/src/ThemeContext.tsx', 'r', encoding='utf-8') as f:
    content = f.read()

content = content.replace("localStorage.setItem('etop-theme', mode);", "localStorage.setItem('etop-theme', mode);\n    document.documentElement.setAttribute('data-theme', mode);")

with open('client/src/ThemeContext.tsx', 'w', encoding='utf-8') as f:
    f.write(content)
