import os
import re

files_info = [
    {
        "file": "d:/ETOP/client/src/pages/DevicesPage.tsx",
        "jsx": """      <ConfirmModal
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
    },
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
    </Box>
  );
}"""
    },
    {
        "file": "d:/ETOP/client/src/pages/UsersPage.tsx",
        "jsx": """      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete user "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
  );
}"""
    },
    {
        "file": "d:/ETOP/client/src/pages/RolesPage.tsx",
        "jsx": """      <ConfirmModal
        open={confirmState.open}
        title={t("dashboard.delete")}
        content={`Are you sure you want to delete role "${confirmState.name}"? This action cannot be undone.`}
        confirmText={t("dashboard.delete")}
        cancelText={t("rules.cancel")}
        confirmColor="error"
        onConfirm={confirmDelete}
        onCancel={() => setConfirmState({ open: false, id: '', name: '' })}
      />
    </Box>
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
    </Box>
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
        # The correct regex: find the last closing tag, which could be </Box>, then ), then ;, then }
        # Let's just find the last </Box> and the end of file.
        # r'</Box>\s*\)\s*;\s*}\s*$'
        
        # Simpler approach: find the last `</Box>` in the file, and replace from there to the end.
        last_box_idx = content.rfind('</Box>')
        if last_box_idx != -1:
            new_content = content[:last_box_idx] + info['jsx']
            with open(path, 'w', encoding='utf-8') as f:
                f.write(new_content)
            print(f"Fixed {path}")
        else:
            print(f"Could not find </Box> in {path}")
    else:
        print(f"Already injected in {path}")

