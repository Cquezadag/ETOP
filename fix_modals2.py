import os

files_info = [
    {
        "file": "d:/ETOP/client/src/pages/RulesPage.tsx",
        "jsx": """      <ConfirmModal
        open={confirmState.open}
        title={t("rules.delete")}
        content={`Are you sure you want to delete rule "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("rules.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </div>
  );
}"""
    },
    {
        "file": "d:/ETOP/client/src/pages/NotificationPreferencesPage.tsx",
        "jsx": """      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete this preference for user "${confirmState.name}"?`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </div>
  );
}"""
    },
    {
        "file": "d:/ETOP/client/src/pages/DeviceDetailPage.tsx",
        "jsx": """      <ConfirmModal
        open={confirmOpen}
        title={t("devices.delete")}
        content={`Are you sure you want to delete device "${device.deviceName}"? This action cannot be undone.`}
        confirmText={t("devices.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmOpen(false)}
      />
    </div>
  );
}"""
    }
]

for info in files_info:
    path = info['file']
    if not os.path.exists(path): continue
    with open(path, 'r', encoding='utf-8') as f:
        content = f.read()
    
    if '<ConfirmModal' not in content:
        last_box_idx = content.rfind('</div>')
        if last_box_idx != -1:
            new_content = content[:last_box_idx] + info['jsx']
            with open(path, 'w', encoding='utf-8') as f:
                f.write(new_content)
            print(f"Fixed {path}")
        else:
            print(f"Could not find </div> in {path}")
    else:
        print(f"Already injected in {path}")

