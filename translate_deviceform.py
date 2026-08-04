import re

filepath = 'd:/ETOP/client/src/pages/DeviceFormPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useNavigate, useParams } from 'react-router-dom';", "import { useNavigate, useParams } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function DeviceFormPage() {", "export default function DeviceFormPage() {\n  const { t } = useTranslation();")

replacements = [
    (r">New Device<", r">{t('devices.newDevice')}<"),
    (r">Edit Device<", r">{t('devices.edit')}<"),
    (r">Create Device<", r">{t('devices.newDevice')}<"),
    (r'label="Device Name"', r'label={t("device.name")}'),
    (r'label="Manufacturer"', r'label={t("devices.table.manufacturer")}'),
    (r'label="Model"', r'label={t("devices.table.model")}'),
    (r'label="Serial Number"', r'label={t("device.serial")}'),
    (r'label="Adapter"', r'label={t("device.adapter")}'),
    (r'label="Location"', r'label={t("devices.table.location")}'),
    (r'label="Status"', r'label={t("devices.status")}'),
    (r'>Cancel<', r'>{t("rules.cancel")}<'),
    (r'>Create Device<', r'>{t("devices.newDevice")}<'),
    (r'>Update Device<', r'>{t("rules.update")}<'),
    (r'>Loading device...<', r'>{t("rules.loading")}<'), # reuse loading text but let's change it
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

content = content.replace('>Loading device...<', '>Loading...<')

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DeviceFormPage translated.")
