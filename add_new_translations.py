import re

filepath = 'd:/ETOP/client/src/i18n.ts'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# Define the additions
additions = {
    'en': '''    devices: {
      title: "Devices",
      newDevice: "New Device",
      search: "Search devices...",
      status: "Status",
      allStatus: "All Status",
      loadingError: "Error loading devices",
      noDevices: "No devices found. Create your first device to get started.",
      table: {
        name: "Name",
        type: "Type",
        manufacturer: "Manufacturer",
        model: "Model",
        status: "Status",
        location: "Location",
        actions: "Actions"
      },
      view: "View",
      edit: "Edit",
      delete: "Delete"
    },
    users: {
      title: "Users",
      newUser: "New User",
      search: "Search users...",
      role: "Role",
      allRoles: "All Roles",
      table: {
        name: "Name",
        email: "Email",
        role: "Role",
        status: "Status",
        actions: "Actions"
      },
      active: "Active",
      inactive: "Inactive"
    },''',
    'es': '''    devices: {
      title: "Dispositivos",
      newDevice: "Nuevo Dispositivo",
      search: "Buscar dispositivos...",
      status: "Estado",
      allStatus: "Todos los estados",
      loadingError: "Error al cargar dispositivos",
      noDevices: "No se encontraron dispositivos. Crea tu primer dispositivo para empezar.",
      table: {
        name: "Nombre",
        type: "Tipo",
        manufacturer: "Fabricante",
        model: "Modelo",
        status: "Estado",
        location: "Ubicación",
        actions: "Acciones"
      },
      view: "Ver",
      edit: "Editar",
      delete: "Eliminar"
    },
    users: {
      title: "Usuarios",
      newUser: "Nuevo Usuario",
      search: "Buscar usuarios...",
      role: "Rol",
      allRoles: "Todos los Roles",
      table: {
        name: "Nombre",
        email: "Correo",
        role: "Rol",
        status: "Estado",
        actions: "Acciones"
      },
      active: "Activo",
      inactive: "Inactivo"
    },''',
    'fr': '''    devices: {
      title: "Appareils",
      newDevice: "Nouvel Appareil",
      search: "Rechercher des appareils...",
      status: "Statut",
      allStatus: "Tous les statuts",
      loadingError: "Erreur de chargement des appareils",
      noDevices: "Aucun appareil trouvé. Créez votre premier appareil pour commencer.",
      table: {
        name: "Nom",
        type: "Type",
        manufacturer: "Fabricant",
        model: "Modèle",
        status: "Statut",
        location: "Emplacement",
        actions: "Actions"
      },
      view: "Voir",
      edit: "Modifier",
      delete: "Supprimer"
    },
    users: {
      title: "Utilisateurs",
      newUser: "Nouvel Utilisateur",
      search: "Rechercher des utilisateurs...",
      role: "Rôle",
      allRoles: "Tous les rôles",
      table: {
        name: "Nom",
        email: "Email",
        role: "Rôle",
        status: "Statut",
        actions: "Actions"
      },
      active: "Actif",
      inactive: "Inactif"
    },''',
    'it': '''    devices: {
      title: "Dispositivi",
      newDevice: "Nuovo Dispositivo",
      search: "Cerca dispositivi...",
      status: "Stato",
      allStatus: "Tutti gli stati",
      loadingError: "Errore nel caricamento dei dispositivi",
      noDevices: "Nessun dispositivo trovato. Crea il tuo primo dispositivo per iniziare.",
      table: {
        name: "Nome",
        type: "Tipo",
        manufacturer: "Produttore",
        model: "Modello",
        status: "Stato",
        location: "Posizione",
        actions: "Azioni"
      },
      view: "Visualizza",
      edit: "Modifica",
      delete: "Elimina"
    },
    users: {
      title: "Utenti",
      newUser: "Nuovo Utente",
      search: "Cerca utenti...",
      role: "Ruolo",
      allRoles: "Tutti i ruoli",
      table: {
        name: "Nome",
        email: "Email",
        role: "Ruolo",
        status: "Stato",
        actions: "Azioni"
      },
      active: "Attivo",
      inactive: "Inattivo"
    },''',
    'id': '''    devices: {
      title: "Perangkat",
      newDevice: "Perangkat Baru",
      search: "Cari perangkat...",
      status: "Status",
      allStatus: "Semua Status",
      loadingError: "Kesalahan memuat perangkat",
      noDevices: "Tidak ada perangkat yang ditemukan. Buat perangkat pertama Anda untuk memulai.",
      table: {
        name: "Nama",
        type: "Tipe",
        manufacturer: "Pabrikan",
        model: "Model",
        status: "Status",
        location: "Lokasi",
        actions: "Tindakan"
      },
      view: "Lihat",
      edit: "Edit",
      delete: "Hapus"
    },
    users: {
      title: "Pengguna",
      newUser: "Pengguna Baru",
      search: "Cari pengguna...",
      role: "Peran",
      allRoles: "Semua Peran",
      table: {
        name: "Nama",
        email: "Email",
        role: "Peran",
        status: "Status",
        actions: "Tindakan"
      },
      active: "Aktif",
      inactive: "Tidak Aktif"
    },'''
}

# Insert for each language
for lang in ['en', 'es', 'fr', 'it', 'id']:
    pattern = f"const {lang} = {{"
    replacement = f"const {lang} = {{\n{additions[lang]}"
    content = content.replace(pattern, replacement)

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)
print("Updated i18n.ts")
