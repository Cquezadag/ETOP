import re

filepath = 'd:/ETOP/client/src/pages/DevicesPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Add import ConfirmModal
if "ConfirmModal" not in content:
    content = content.replace("import { useAuth } from '../auth/AuthContext';", "import { useAuth } from '../auth/AuthContext';\nimport { ConfirmModal } from '../components/ConfirmModal';")

# 2. Add state inside component
if "confirmState" not in content:
    content = content.replace("const deleteDevice = useDeleteDevice();", "const deleteDevice = useDeleteDevice();\n  const [confirmState, setConfirmState] = useState({ open: false, id: '', name: '' });")

# 3. Modify handleDelete
old_handleDelete = """  const handleDelete = async (id: string, name: string) => {
    if (!confirm(`Delete device "${name}"? This will mark it as decommissioned.`)) return;
    deleteDevice.mutate(id);
  };"""
new_handleDelete = """  const handleDelete = (id: string, name: string) => {
    setConfirmState({ open: true, id, name });
  };

  const confirmDelete = () => {
    if (confirmState.id) deleteDevice.mutate(confirmState.id);
    setConfirmState({ open: false, id: '', name: '' });
  };"""
content = content.replace(old_handleDelete, new_handleDelete)

# 4. Inject <ConfirmModal /> at the bottom
modal_jsx = """
      <ConfirmModal
        open={confirmState.open}
        title={t("devices.delete")}
        content={`Are you sure you want to delete device "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}"""
content = re.sub(r'</Box>\s*;\s*}\s*$', modal_jsx, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DevicesPage updated with ConfirmModal")
