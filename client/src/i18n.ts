import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

const en = {
    notifications: {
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
    },
    devices: {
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
    },
  dashboard: {
    title: "NOC Dashboard",
    totalDevices: "Total Devices",
    online: "Online",
    warning: "Warning",
    offline: "Offline",
    maintenance: "Maintenance",
    activeAlerts: "Active Alerts",
    active: "active",
    noActiveAlerts: "No active alerts. All systems operational.",
    signalQuality: "Signal Quality",
    noSignalData: "No signal data available",
    recentEvents: "Recent Events",
    levels: {
      critical: "Critical",
      high: "High",
      medium: "Medium",
      low: "Low",
      excellent: "Excellent",
      good: "Good",
      fair: "Fair",
      poor: "Poor",
      noSignal: "No Signal"
    },
    actions: {
      device: "Device",
      ack: "Ack",
      resolve: "Resolve"
    }
  },
  rules: {
    title: "Alert Rules",
    newRule: "+ New Rule",
    createRule: "Create Rule",
    editRule: "Edit Rule",
    ruleId: "Rule ID",
    threshold: "Threshold",
    operator: "Operator",
    severity: "Severity",
    create: "Create",
    update: "Update",
    cancel: "Cancel",
    loading: "Loading rules...",
    table: {
      ruleId: "Rule ID",
      name: "Name",
      streamMetric: "Stream/Metric",
      condition: "Condition",
      severity: "Severity",
      status: "Status"
    },
    active: "Active",
    inactive: "Inactive",
    edit: "Edit",
    delete: "Delete",
    default: "Default"
  },
  nav: {
    dashboard: "Dashboard",
    devices: "Devices",
    alertRules: "Alert Rules",
    notifications: "Notifications",
    users: "Users",
    roles: "Roles & Permissions",
    signOut: "Sign Out"
  },
  roles: {
    title: "Roles & Permissions",
    create: "Create Role",
    edit: "Edit Role",
    name: "Role Name",
    description: "Description",
    permissions: "Permissions",
    noRoles: "No roles found.",
    cancel: "Cancel",
    save: "Save",
    search: "Search roles...",
    searchPermissions: "Search permissions...",
    grant: "Grant",
    revoke: "Revoke"
  },
  device: {
    back: "Back",
    edit: "Edit",
    delete: "Delete",
    overview: "Overview",
    commands: "Commands",
    schedule: "Schedule",
    recordings: "Recordings",
    information: "Device Information",
    name: "Device Name",
    serial: "Serial Number",
    adapter: "Adapter",
    lastSeen: "Last Seen",
    createdAt: "Created At",
    recentTelemetry: "Recent Telemetry",
    recentCommands: "Recent Commands",
    noTelemetry: "No telemetry data yet.",
    noCommands: "No recent commands."
  },
  dialer: {
    enterNumber: "Enter number",
    call: "Call",
    clear: "Clear",
    freeInmarsat: "Free Inmarsat",
    voicemail: "Voicemail",
    del: "Del"
  },
  softphone: {
    title: "Monitoring Softphone",
    instruction: "To monitor a call, you need to dial 555",
    connect: "Connect to Asterisk",
    disconnect: "Disconnect",
    connecting: "Connecting...",
    connected: "Connected",
    disconnected: "Disconnected",
    calling: "Calling...",
    hangup: "Hang Up",
    dial555: "Dial 555 (Monitor)",
    extension: "Extension",
    password: "Password",
    wssUrl: "WSS URL",
    saveConfig: "Save Config",
    autoMonitor: "Auto-monitoring active call...",
    waiting: "Waiting for an active call...",
    unmute: "Click to unmute",
    monitoringAudio: "Listening..."
  }
};

const es = {
    notifications: {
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
    },
    devices: {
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
    },
  dashboard: {
    title: "Panel NOC",
    totalDevices: "Total de Dispositivos",
    online: "En Línea",
    warning: "Advertencia",
    offline: "Desconectado",
    maintenance: "Mantenimiento",
    activeAlerts: "Alertas Activas",
    active: "activas",
    noActiveAlerts: "No hay alertas activas. Todos los sistemas operativos.",
    signalQuality: "Calidad de Señal",
    noSignalData: "No hay datos de señal disponibles",
    recentEvents: "Eventos Recientes",
    levels: {
      critical: "Crítico",
      high: "Alto",
      medium: "Medio",
      low: "Bajo",
      excellent: "Excelente",
      good: "Buena",
      fair: "Regular",
      poor: "Mala",
      noSignal: "Sin Señal"
    },
    actions: {
      device: "Dispositivo",
      ack: "Reconocer",
      resolve: "Resolver"
    }
  },
  rules: {
    title: "Reglas de Alerta",
    newRule: "+ Nueva Regla",
    createRule: "Crear Regla",
    editRule: "Editar Regla",
    ruleId: "ID de Regla",
    threshold: "Umbral",
    operator: "Operador",
    severity: "Severidad",
    create: "Crear",
    update: "Actualizar",
    cancel: "Cancelar",
    loading: "Cargando reglas...",
    table: {
      ruleId: "ID Regla",
      name: "Nombre",
      streamMetric: "Flujo/Métrica",
      condition: "Condición",
      severity: "Severidad",
      status: "Estado"
    },
    active: "Activo",
    inactive: "Inactivo",
    edit: "Editar",
    delete: "Eliminar",
    default: "Por Defecto"
  },
  nav: {
    dashboard: "Panel",
    devices: "Dispositivos",
    alertRules: "Reglas de Alerta",
    notifications: "Notificaciones",
    users: "Usuarios",
    roles: "Roles y Permisos",
    signOut: "Cerrar Sesión"
  },
  roles: {
    title: "Roles y Permisos",
    create: "Crear Rol",
    edit: "Editar Rol",
    name: "Nombre del Rol",
    description: "Descripción",
    permissions: "Permisos",
    noRoles: "No se encontraron roles.",
    cancel: "Cancelar",
    save: "Guardar",
    search: "Buscar roles...",
    searchPermissions: "Buscar permisos...",
    grant: "Conceder",
    revoke: "Revocar"
  },
  device: {
    back: "Volver",
    edit: "Editar",
    delete: "Eliminar",
    overview: "Resumen",
    commands: "Comandos",
    schedule: "Horarios",
    recordings: "Grabaciones",
    information: "Información del Dispositivo",
    name: "Nombre del Dispositivo",
    serial: "Número de Serie",
    adapter: "Adaptador",
    lastSeen: "Última vez visto",
    createdAt: "Creado en",
    recentTelemetry: "Telemetría Reciente",
    recentCommands: "Comandos Recientes",
    noTelemetry: "Sin datos de telemetría aún.",
    noCommands: "Sin comandos recientes."
  },
  dialer: {
    enterNumber: "Ingresar número",
    call: "Llamar",
    clear: "Borrar",
    freeInmarsat: "Inmarsat Gratis",
    voicemail: "Buzón de voz",
    del: "Borrar"
  },
  softphone: {
    title: "Softphone de Monitoreo",
    instruction: "Para el monitoreo de llamada se necesita marcar el 555",
    connect: "Conectar a Asterisk",
    disconnect: "Desconectar",
    connecting: "Conectando...",
    connected: "Conectado",
    disconnected: "Desconectado",
    calling: "Llamando...",
    hangup: "Colgar",
    dial555: "Marcar 555 (Monitorear)",
    extension: "Extensión",
    password: "Contraseña",
    wssUrl: "URL WSS",
    saveConfig: "Guardar Configuración",
    autoMonitor: "Monitoreo automático de llamada activa...",
    waiting: "Esperando llamada activa...",
    unmute: "Clic para activar audio",
    monitoringAudio: "Escuchando..."
  }
};

const fr = {
    notifications: {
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
    },
    devices: {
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
    },
  dashboard: {
    title: "Tableau de Bord NOC",
    totalDevices: "Total des Appareils",
    online: "En Ligne",
    warning: "Avertissement",
    offline: "Hors Ligne",
    maintenance: "Maintenance",
    activeAlerts: "Alertes Actives",
    active: "actives",
    noActiveAlerts: "Aucune alerte active. Tous les systèmes sont opérationnels.",
    signalQuality: "Qualité du Signal",
    noSignalData: "Aucune donnée de signal disponible",
    recentEvents: "Événements Récents",
    levels: {
      critical: "Critique",
      high: "Élevé",
      medium: "Moyen",
      low: "Faible",
      excellent: "Excellent",
      good: "Bon",
      fair: "Passable",
      poor: "Faible",
      noSignal: "Pas de Signal"
    },
    actions: {
      device: "Appareil",
      ack: "Acquitter",
      resolve: "Résoudre"
    }
  },
  rules: {
    title: "Règles d'Alerte",
    newRule: "+ Nouvelle Règle",
    createRule: "Créer une Règle",
    editRule: "Modifier la Règle",
    ruleId: "ID de Règle",
    threshold: "Seuil",
    operator: "Opérateur",
    severity: "Sévérité",
    create: "Créer",
    update: "Mettre à jour",
    cancel: "Annuler",
    loading: "Chargement des règles...",
    table: {
      ruleId: "ID Règle",
      name: "Nom",
      streamMetric: "Flux/Métrique",
      condition: "Condition",
      severity: "Sévérité",
      status: "Statut"
    },
    active: "Actif",
    inactive: "Inactif",
    edit: "Modifier",
    delete: "Supprimer",
    default: "Défaut"
  },
  nav: {
    dashboard: "Tableau de Bord",
    devices: "Appareils",
    alertRules: "Règles d'Alerte",
    notifications: "Notifications",
    users: "Utilisateurs",
    roles: "Rôles et Permissions",
    signOut: "Se Déconnecter"
  },
  roles: {
    title: "Rôles et Permissions",
    create: "Créer un Rôle",
    edit: "Modifier le Rôle",
    name: "Nom du Rôle",
    description: "Description",
    permissions: "Permissions",
    noRoles: "Aucun rôle trouvé.",
    cancel: "Annuler",
    save: "Enregistrer",
    search: "Rechercher des rôles...",
    searchPermissions: "Rechercher des permissions...",
    grant: "Accorder",
    revoke: "Révoquer"
  },
  device: {
    back: "Retour",
    edit: "Modifier",
    delete: "Supprimer",
    overview: "Aperçu",
    commands: "Commandes",
    schedule: "Horaires",
    recordings: "Enregistrements",
    information: "Informations sur l'Appareil",
    name: "Nom de l'Appareil",
    serial: "Numéro de Série",
    adapter: "Adaptateur",
    lastSeen: "Vu la Dernière Fois",
    createdAt: "Créé le",
    recentTelemetry: "Télémétrie Récente",
    recentCommands: "Commandes Récentes",
    noTelemetry: "Aucune donnée de télémétrie.",
    noCommands: "Aucune commande récente."
  },
  dialer: {
    enterNumber: "Entrer le numéro",
    call: "Appeler",
    clear: "Effacer",
    freeInmarsat: "Inmarsat Gratuit",
    voicemail: "Messagerie vocale",
    del: "Suppr"
  },
  softphone: {
    title: "Softphone de Surveillance",
    instruction: "Pour surveiller un appel, vous devez composer le 555",
    connect: "Se connecter à Asterisk",
    disconnect: "Déconnecter",
    connecting: "Connexion...",
    connected: "Connecté",
    disconnected: "Déconnecté",
    calling: "Appel...",
    hangup: "Raccrocher",
    dial555: "Composer 555 (Surveiller)",
    extension: "Extension",
    password: "Mot de passe",
    wssUrl: "URL WSS",
    saveConfig: "Sauvegarder la Config",
    autoMonitor: "Surveillance automatique en cours...",
    waiting: "En attente d'un appel actif..."
  }
};

const id = {
    notifications: {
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
    },
    devices: {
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
    },
  dashboard: {
    title: "Dasbor NOC",
    totalDevices: "Total Perangkat",
    online: "Daring",
    warning: "Peringatan",
    offline: "Luring",
    maintenance: "Pemeliharaan",
    activeAlerts: "Peringatan Aktif",
    active: "aktif",
    noActiveAlerts: "Tidak ada peringatan aktif. Semua sistem beroperasi.",
    signalQuality: "Kualitas Sinyal",
    noSignalData: "Tidak ada data sinyal tersedia",
    recentEvents: "Acara Terbaru",
    levels: {
      critical: "Kritis",
      high: "Tinggi",
      medium: "Sedang",
      low: "Rendah",
      excellent: "Sangat Baik",
      good: "Baik",
      fair: "Cukup",
      poor: "Buruk",
      noSignal: "Tidak ada sinyal"
    },
    actions: {
      device: "Perangkat",
      ack: "Konfirmasi",
      resolve: "Selesaikan"
    }
  },
  rules: {
    title: "Aturan Peringatan",
    newRule: "+ Aturan Baru",
    createRule: "Buat Aturan",
    editRule: "Edit Aturan",
    ruleId: "ID Aturan",
    threshold: "Ambang Batas",
    operator: "Operator",
    severity: "Tingkat Keparahan",
    create: "Buat",
    update: "Perbarui",
    cancel: "Batal",
    loading: "Memuat aturan...",
    table: {
      ruleId: "ID Aturan",
      name: "Nama",
      streamMetric: "Aliran/Metrik",
      condition: "Kondisi",
      severity: "Keparahan",
      status: "Status"
    },
    active: "Aktif",
    inactive: "Tidak Aktif",
    edit: "Edit",
    delete: "Hapus",
    default: "Bawaan"
  },
  nav: {
    dashboard: "Dasbor",
    devices: "Perangkat",
    alertRules: "Aturan Peringatan",
    notifications: "Notifikasi",
    users: "Pengguna",
    roles: "Peran & Izin",
    signOut: "Keluar"
  },
  roles: {
    title: "Peran & Izin",
    create: "Buat Peran",
    edit: "Edit Peran",
    name: "Nama Peran",
    description: "Deskripsi",
    permissions: "Izin",
    noRoles: "Tidak ada peran ditemukan.",
    cancel: "Batal",
    save: "Simpan",
    search: "Cari peran...",
    searchPermissions: "Cari izin...",
    grant: "Beri Izin",
    revoke: "Cabut Izin"
  },
  device: {
    back: "Kembali",
    edit: "Edit",
    delete: "Hapus",
    overview: "Ringkasan",
    commands: "Perintah",
    schedule: "Jadwal",
    recordings: "Rekaman",
    information: "Informasi Perangkat",
    name: "Nama Perangkat",
    serial: "Nomor Seri",
    adapter: "Adaptor",
    lastSeen: "Terakhir Dilihat",
    createdAt: "Dibuat Pada",
    recentTelemetry: "Telemetri Terbaru",
    recentCommands: "Perintah Terbaru",
    noTelemetry: "Belum ada data telemetri.",
    noCommands: "Tidak ada perintah terbaru."
  },
  dialer: {
    enterNumber: "Masukkan nomor",
    call: "Panggil",
    clear: "Hapus",
    freeInmarsat: "Inmarsat Gratis",
    voicemail: "Pesan Suara",
    del: "Hapus"
  },
  softphone: {
    title: "Softphone Pemantauan",
    instruction: "Untuk memantau panggilan, Anda harus menghubungi 555",
    connect: "Hubungkan ke Asterisk",
    disconnect: "Putuskan",
    connecting: "Menghubungkan...",
    connected: "Terhubung",
    disconnected: "Terputus",
    calling: "Memanggil...",
    hangup: "Tutup",
    dial555: "Hubungi 555 (Pantau)",
    extension: "Ekstensi",
    password: "Kata Sandi",
    wssUrl: "URL WSS",
    saveConfig: "Simpan Konfigurasi",
    autoMonitor: "Pemantauan otomatis aktif...",
    waiting: "Menunggu panggilan aktif..."
  }
};

const it = {
    notifications: {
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
    },
    devices: {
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
    },
  dashboard: {
    title: "Dashboard NOC",
    totalDevices: "Dispositivi Totali",
    online: "In Linea",
    warning: "Avviso",
    offline: "Non in Linea",
    maintenance: "Manutenzione",
    activeAlerts: "Allarmi Attivi",
    active: "attivi",
    noActiveAlerts: "Nessun allarme attivo. Tutti i sistemi sono operativi.",
    signalQuality: "Qualità del Segnale",
    noSignalData: "Nessun dato di segnale disponibile",
    recentEvents: "Eventi Recenti",
    levels: {
      critical: "Critico",
      high: "Alto",
      medium: "Medio",
      low: "Basso",
      excellent: "Eccellente",
      good: "Buono",
      fair: "Discreto",
      poor: "Scarso",
      noSignal: "Nessun Segnale"
    },
    actions: {
      device: "Dispositivo",
      ack: "Riconosci",
      resolve: "Risolvi"
    }
  },
  rules: {
    title: "Regole di Allarme",
    newRule: "+ Nuova Regola",
    createRule: "Crea Regola",
    editRule: "Modifica Regola",
    ruleId: "ID Regola",
    threshold: "Soglia",
    operator: "Operatore",
    severity: "Severità",
    create: "Crea",
    update: "Aggiorna",
    cancel: "Annulla",
    loading: "Caricamento regole...",
    table: {
      ruleId: "ID Regola",
      name: "Nome",
      streamMetric: "Flusso/Metrica",
      condition: "Condizione",
      severity: "Severità",
      status: "Stato"
    },
    active: "Attivo",
    inactive: "Inattivo",
    edit: "Modifica",
    delete: "Elimina",
    default: "Predefinito"
  },
  nav: {
    dashboard: "Cruscotto",
    devices: "Dispositivi",
    alertRules: "Regole di Avviso",
    notifications: "Notifiche",
    users: "Utenti",
    roles: "Ruoli e Permessi",
    signOut: "Disconnettersi"
  },
  roles: {
    title: "Ruoli e Permessi",
    create: "Crea Ruolo",
    edit: "Modifica Ruolo",
    name: "Nome del Ruolo",
    description: "Descrizione",
    permissions: "Permessi",
    noRoles: "Nessun ruolo trovato.",
    cancel: "Annulla",
    save: "Salva",
    search: "Cerca ruoli...",
    searchPermissions: "Cerca permessi...",
    grant: "Concedi",
    revoke: "Revoca"
  },
  device: {
    back: "Indietro",
    edit: "Modifica",
    delete: "Elimina",
    overview: "Panoramica",
    commands: "Comandi",
    schedule: "Programma",
    recordings: "Registrazioni",
    information: "Informazioni Dispositivo",
    name: "Nome Dispositivo",
    serial: "Numero di Serie",
    adapter: "Adattatore",
    lastSeen: "Ultimo Accesso",
    createdAt: "Creato Il",
    recentTelemetry: "Telemetria Recente",
    recentCommands: "Comandi Recenti",
    noTelemetry: "Nessun dato di telemetria.",
    noCommands: "Nessun comando recente."
  },
  dialer: {
    enterNumber: "Inserisci numero",
    call: "Chiama",
    clear: "Pulisci",
    freeInmarsat: "Inmarsat Gratuito",
    voicemail: "Segreteria Telefonica",
    del: "Canc"
  },
  softphone: {
    title: "Softphone di Monitoraggio",
    instruction: "Per monitorare una chiamata, devi comporre il 555",
    connect: "Connetti ad Asterisk",
    disconnect: "Disconnetti",
    connecting: "Connessione...",
    connected: "Connesso",
    disconnected: "Disconnesso",
    calling: "In Chiamata...",
    hangup: "Riagganciare",
    dial555: "Componi 555 (Monitora)",
    extension: "Estensione",
    password: "Password",
    wssUrl: "URL WSS",
    saveConfig: "Salva Config",
    autoMonitor: "Monitoraggio automatico in corso...",
    waiting: "In attesa di una chiamata attiva..."
  }
};

const resources = {
  en: { translation: en },
  es: { translation: es },
  fr: { translation: fr },
  id: { translation: id },
  it: { translation: it }
};

i18n
  .use(LanguageDetector)
  .use(initReactI18next)
  .init({
    resources,
    fallbackLng: 'en',
    interpolation: {
      escapeValue: false 
    }
  });

export default i18n;
