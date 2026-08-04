import re

filepath = 'd:/ETOP/client/src/pages/DeviceDetailPage.tsx'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Add import ConfirmModal
if "ConfirmModal" not in content:
    content = content.replace("import { useAuth } from '../auth/AuthContext';", "import { useAuth } from '../auth/AuthContext';\nimport { ConfirmModal } from '../components/ConfirmModal';")

# 2. Add state inside component
if "confirmOpen" not in content:
    content = content.replace("const canDelete = hasPermission('device:delete');", "const canDelete = hasPermission('device:delete');\n  const [confirmOpen, setConfirmOpen] = useState(false);")

# 3. Modify handleDelete
old_handleDelete = """  const handleDelete = async () => {
    if (!confirm('Are you sure you want to delete this device?')) return;
    await deleteDevice.mutateAsync(id!);
    navigate('/devices');
  };"""
new_handleDelete = """  const handleDelete = () => {
    setConfirmOpen(true);
  };

  const confirmDelete = async () => {
    await deleteDevice.mutateAsync(id!);
    navigate('/devices');
  };"""
content = content.replace(old_handleDelete, new_handleDelete)

# 4. Inject <ConfirmModal /> at the bottom
modal_jsx = """
      <ConfirmModal
        open={confirmOpen}
        title={t("devices.delete")}
        content={`Are you sure you want to delete this device? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmOpen(false)}
      />
    </div>
  );
}"""
content = re.sub(r'</div>\s*;\s*}\s*$', modal_jsx, content)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print("DeviceDetailPage updated with ConfirmModal")
