import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

const en = {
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
    saveConfig: "Save Config"
  }
};

const es = {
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
    saveConfig: "Guardar Configuración"
  }
};

const fr = {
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
    saveConfig: "Sauvegarder la Config"
  }
};

const id = {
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
    saveConfig: "Simpan Konfigurasi"
  }
};

const it = {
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
    saveConfig: "Salva Config"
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
