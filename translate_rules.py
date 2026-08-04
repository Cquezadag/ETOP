import re

filepath = 'd:/ETOP/client/src/pages/RulesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

if "useTranslation" not in content:
    content = content.replace("import { useNavigate } from 'react-router-dom';", "import { useNavigate } from 'react-router-dom';\nimport { useTranslation } from 'react-i18next';")

if "const { t } = useTranslation();" not in content:
    content = content.replace("export default function RulesPage() {", "export default function RulesPage() {\n  const { t } = useTranslation();")
    content = content.replace("function AlertRuleForm(", "function AlertRuleForm(") 
    
    # AlertRuleForm doesn't have useTranslation yet
    if "export function AlertRuleForm" not in content:
        content = content.replace("function AlertRuleForm({", "function AlertRuleForm({\n  const { t } = useTranslation();\n")
    else:
        # I need a more robust regex or string replace for AlertRuleForm
        pass

# Let's add useTranslation to AlertRuleForm manually
content = re.sub(r'function AlertRuleForm\(\{([^\}]+)\}\s*\{\s*', r'function AlertRuleForm({\1} { \n  const { t } = useTranslation();\n', content)


replacements = [
    (r">Alert Rules<", r">{t('rules.title')}<"),
    (r">\+ New Rule<", r">{t('rules.newRule')}<"),
    (r">Create Rule<", r">{t('rules.createRule')}<"),
    (r">Edit Rule<", r">{t('rules.editRule')}<"),
    (r'label="Name"', r'label={t("rules.table.name")}'),
    (r'label="Stream / Metric"', r'label={t("rules.table.streamMetric")}'),
    (r'label="Operator"', r'label={t("rules.operator")}'),
    (r'label="Threshold"', r'label={t("rules.threshold")}'),
    (r'label="Severity"', r'label={t("rules.severity")}'),
    (r'>Cancel<', r'>{t("rules.cancel")}<'),
    (r'>Create<', r'>{t("rules.create")}<'),
    (r'>Update<', r'>{t("rules.update")}<'),
    (r'>Loading rules...<', r'>{t("rules.loading")}<'),
    (r'>Rule ID<', r'>{t("rules.table.ruleId")}<'),
    (r'>Condition<', r'>{t("rules.table.condition")}<'),
    (r'>Status<', r'>{t("rules.table.status")}<'),
    (r'>Active<', r'>{t("rules.active")}<'),
    (r'>Inactive<', r'>{t("rules.inactive")}<'),
    (r'>Edit<', r'>{t("rules.edit")}<'),
    (r'>Delete<', r'>{t("rules.delete")}<'),
]

for pattern, repl in replacements:
    content = re.sub(pattern, repl, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("RulesPage translated.")
