import re

filepath = 'd:/ETOP/client/src/pages/RolesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Add import ConfirmModal
if "ConfirmModal" not in content:
    content = content.replace("import { useAuth } from '../auth/AuthContext';", "import { useAuth } from '../auth/AuthContext';\nimport { ConfirmModal } from '../components/ConfirmModal';")

# 2. Add state inside component
if "confirmState" not in content:
    content = content.replace("const [loading, setLoading] = useState(true);", "const [loading, setLoading] = useState(true);\n  const [confirmState, setConfirmState] = useState({ open: false, id: '' });")

# 3. Modify handleDelete
old_handleDelete = """  const handleDelete = async (id: string) => {
    if (confirm('Delete this role?')) {
      try {
        await api.deleteRole(id);
        fetchRoles();
      } catch (err) {
        console.error(err);
      }
    }
  };"""
new_handleDelete = """  const handleDelete = (id: string) => {
    setConfirmState({ open: true, id });
  };

  const confirmDelete = async () => {
    if (confirmState.id) {
      try {
        await api.deleteRole(confirmState.id);
        fetchRoles();
      } catch (err) {
        console.error(err);
      }
    }
    setConfirmState({ open: false, id: '' });
  };"""
content = content.replace(old_handleDelete, new_handleDelete)

# 4. Inject <ConfirmModal /> at the bottom
modal_jsx = """
      <ConfirmModal
        open={confirmState.open}
        title={t("devices.delete")}
        content={`Are you sure you want to delete this role? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '' })}
      />
    </div>
  );
}"""
content = re.sub(r'</div>\s*;\s*}\s*$', modal_jsx, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("RolesPage updated with ConfirmModal")
