import re

filepath = 'd:/ETOP/client/src/pages/NotificationPreferencesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Add import ConfirmModal
if "ConfirmModal" not in content:
    content = content.replace("import { useAuth } from '../auth/AuthContext';", "import { useAuth } from '../auth/AuthContext';\nimport { ConfirmModal } from '../components/ConfirmModal';")

# 2. Add state inside component
if "confirmState" not in content:
    content = content.replace("const deletePref = useDeleteNotificationPreference();", "const deletePref = useDeleteNotificationPreference();\n  const [confirmState, setConfirmState] = useState({ open: false, id: '' });")

# 3. Modify handleDelete
old_handleDelete = """  const handleDelete = (id: string) => {
    if (!confirm('Are you sure you want to delete this preference?')) return;
    deletePref.mutate(id);
  };"""
new_handleDelete = """  const handleDelete = (id: string) => {
    setConfirmState({ open: true, id });
  };

  const confirmDelete = () => {
    if (confirmState.id) deletePref.mutate(confirmState.id);
    setConfirmState({ open: false, id: '' });
  };"""
content = content.replace(old_handleDelete, new_handleDelete)

# 4. Inject <ConfirmModal /> at the bottom
modal_jsx = """
      <ConfirmModal
        open={confirmState.open}
        title={t("devices.delete")}
        content={`Are you sure you want to delete this notification preference?`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '' })}
      />
    </div>
  );
}"""
content = re.sub(r'</div>\s*;\s*}\s*(function PrefRow|$)', modal_jsx + r'\n\1', content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("NotificationPreferencesPage updated with ConfirmModal")
