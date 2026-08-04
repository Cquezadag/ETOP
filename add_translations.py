import os
import re

i18n_path = 'd:/ETOP/client/src/i18n.ts'

with open(i18n_path, 'r', encoding='utf-8') as f:
    content = f.read()

# Add dashboard and rules sections to English
en_insert = """  dashboard: {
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
  },"""

es_insert = """  dashboard: {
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
  },"""

fr_insert = """  dashboard: {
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
  },"""

it_insert = """  dashboard: {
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
  },"""

id_insert = """  dashboard: {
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
  },"""

content = content.replace('const en = {', f'const en = {{\n{en_insert}')
content = content.replace('const es = {', f'const es = {{\n{es_insert}')
content = content.replace('const fr = {', f'const fr = {{\n{fr_insert}')
content = content.replace('const it = {', f'const it = {{\n{it_insert}')
content = content.replace('const id = {', f'const id = {{\n{id_insert}')

with open(i18n_path, 'w', encoding='utf-8') as f:
    f.write(content)

print("i18n.ts updated successfully")
