import re

filepath = 'd:/ETOP/client/src/pages/UsersPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useNavigate } from 'react-router-dom';", "import { useNavigate } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function UsersPage() {", "export default function UsersPage() {\n  const { t } = useTranslation();")

replacements = [
    (r">Users<", r">{t('users.title')}<"),
    (r">New User<", r">{t('users.newUser')}<"),
    (r'label="Search users..."', r'label={t("users.search")}'),
    (r'label="Role"', r'label={t("users.role")}'),
    (r'>All Roles<', r'>{t("users.allRoles")}<'),
    (r'>Name<', r'>{t("users.table.name")}<'),
    (r'>Email<', r'>{t("users.table.email")}<'),
    (r'>Role<', r'>{t("users.table.role")}<'),
    (r'>Status<', r'>{t("users.table.status")}<'),
    (r'>Actions<', r'>{t("users.table.actions")}<'),
    (r'>Active<', r'>{t("users.active")}<'),
    (r'>Inactive<', r'>{t("users.inactive")}<'),
    (r'>Edit<', r'>{t("devices.edit")}<'), # reusing common terms
    (r'>Delete<', r'>{t("devices.delete")}<'),
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("UsersPage translated.")
