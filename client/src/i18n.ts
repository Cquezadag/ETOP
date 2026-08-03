import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import LanguageDetector from 'i18next-browser-languagedetector';

const resources = {
  en: {
    translation: {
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
    }
  },
  es: {
    translation: {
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
    }
  }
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
