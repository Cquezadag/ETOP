import re

filepath = 'd:/ETOP/client/src/i18n.ts'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# Define the additions
additions = {
    'en': '''    notifications: {
      title: "Notification Preferences",
      newPreference: "+ New Preference",
      create: "Create Preference",
      edit: "Edit Preference",
      channel: "Channel",
      recipient: "Recipient",
      ruleId: "Rule ID (blank = all)",
      severityFilter: "Severity Filter (blank = all)",
      allSeverities: "All Severities",
      criticalOnly: "Critical Only",
      highPlus: "High+",
      mediumPlus: "Medium+",
      updateBtn: "Update",
      createBtn: "Create",
      cancel: "Cancel",
      loading: "Loading notification preferences...",
      table: {
        channel: "Channel",
        recipient: "Recipient",
        rule: "Rule",
        severity: "Severity",
        status: "Status"
      },
      enabled: "Enabled",
      disabled: "Disabled"
    },''',
    'es': '''    notifications: {
      title: "Preferencias de Notificación",
      newPreference: "+ Nueva Preferencia",
      create: "Crear Preferencia",
      edit: "Editar Preferencia",
      channel: "Canal",
      recipient: "Destinatario",
      ruleId: "ID Regla (vacío = todas)",
      severityFilter: "Filtro Severidad (vacío = todas)",
      allSeverities: "Todas",
      criticalOnly: "Solo Crítico",
      highPlus: "Alto+",
      mediumPlus: "Medio+",
      updateBtn: "Actualizar",
      createBtn: "Crear",
      cancel: "Cancelar",
      loading: "Cargando preferencias...",
      table: {
        channel: "Canal",
        recipient: "Destinatario",
        rule: "Regla",
        severity: "Severidad",
        status: "Estado"
      },
      enabled: "Activo",
      disabled: "Inactivo"
    },''',
    'fr': '''    notifications: {
      title: "Préférences de Notification",
      newPreference: "+ Nouvelle Préférence",
      create: "Créer une Préférence",
      edit: "Modifier la Préférence",
      channel: "Canal",
      recipient: "Destinataire",
      ruleId: "ID Règle (vide = toutes)",
      severityFilter: "Filtre de Gravité (vide = toutes)",
      allSeverities: "Toutes",
      criticalOnly: "Critique uniquement",
      highPlus: "Élevée+",
      mediumPlus: "Moyenne+",
      updateBtn: "Mettre à jour",
      createBtn: "Créer",
      cancel: "Annuler",
      loading: "Chargement des préférences...",
      table: {
        channel: "Canal",
        recipient: "Destinataire",
        rule: "Règle",
        severity: "Gravité",
        status: "Statut"
      },
      enabled: "Activé",
      disabled: "Désactivé"
    },''',
    'it': '''    notifications: {
      title: "Preferenze di Notifica",
      newPreference: "+ Nuova Preferenza",
      create: "Crea Preferenza",
      edit: "Modifica Preferenza",
      channel: "Canale",
      recipient: "Destinatario",
      ruleId: "ID Regola (vuoto = tutte)",
      severityFilter: "Filtro Gravità (vuoto = tutte)",
      allSeverities: "Tutte",
      criticalOnly: "Solo Critico",
      highPlus: "Alta+",
      mediumPlus: "Media+",
      updateBtn: "Aggiorna",
      createBtn: "Crea",
      cancel: "Annulla",
      loading: "Caricamento preferenze...",
      table: {
        channel: "Canale",
        recipient: "Destinatario",
        rule: "Regola",
        severity: "Gravità",
        status: "Stato"
      },
      enabled: "Abilitato",
      disabled: "Disabilitato"
    },''',
    'id': '''    notifications: {
      title: "Preferensi Notifikasi",
      newPreference: "+ Preferensi Baru",
      create: "Buat Preferensi",
      edit: "Edit Preferensi",
      channel: "Saluran",
      recipient: "Penerima",
      ruleId: "ID Aturan (kosong = semua)",
      severityFilter: "Filter Keparahan (kosong = semua)",
      allSeverities: "Semua",
      criticalOnly: "Hanya Kritis",
      highPlus: "Tinggi+",
      mediumPlus: "Sedang+",
      updateBtn: "Perbarui",
      createBtn: "Buat",
      cancel: "Batal",
      loading: "Memuat preferensi...",
      table: {
        channel: "Saluran",
        recipient: "Penerima",
        rule: "Aturan",
        severity: "Keparahan",
        status: "Status"
      },
      enabled: "Aktif",
      disabled: "Nonaktif"
    },'''
}

for lang in ['en', 'es', 'fr', 'it', 'id']:
    pattern = f"const {lang} = {{"
    replacement = f"const {lang} = {{\n{additions[lang]}"
    content = content.replace(pattern, replacement)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)
print("Updated i18n.ts with notifications")
