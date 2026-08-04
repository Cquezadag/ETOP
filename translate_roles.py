import re

filepath = 'd:/ETOP/client/src/pages/RolesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useState, useMemo } from 'react';", "import { useState, useMemo } from 'react';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function RolesPage() {", "export default function RolesPage() {\n  const { t } = useTranslation();")
    content = content.replace("function RoleForm(", "function RoleForm(") 
    
    # Adding useTranslation to RoleForm
    content = re.sub(r'function RoleForm\(\{([^\}]+)\}\s*\{\s*', r'function RoleForm({\1} { \n  const { t } = useTranslation();\n', content)


replacements = [
    (r">Roles & Permissions<", r">{t('roles.title')}<"),
    (r">Create Role<", r">{t('roles.create')}<"),
    (r">Edit Role<", r">{t('roles.edit')}<"),
    (r'label="Role Name"', r'label={t("roles.name")}'),
    (r'label="Description"', r'label={t("roles.description")}'),
    (r'placeholder="Search roles..."', r'placeholder={t("roles.search")}'),
    (r'placeholder="Search permissions..."', r'placeholder={t("roles.searchPermissions")}'),
    (r'>Permissions<', r'>{t("roles.permissions")}<'),
    (r'>No roles found\.<', r'>{t("roles.noRoles")}<'),
    (r'>Cancel<', r'>{t("roles.cancel")}<'),
    (r'>Save<', r'>{t("roles.save")}<'),
    (r'>Edit<', r'>{t("devices.edit")}<'),
    (r'>Delete<', r'>{t("devices.delete")}<'),
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("RolesPage translated.")
