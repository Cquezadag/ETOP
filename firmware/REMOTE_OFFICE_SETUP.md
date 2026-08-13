# ETOP - Oficina Remota con Adaptador ESP32

## Visión General

Guía para configurar una oficina remota con un IsatDock 2 Pro conectado a través de un ESP32-S3 como adaptador remoto y un ADDPAC AP200D como gateway FXO→SIP.

```
[Oficina Remota]                              [Oficina Central]
┌───────────────────────────────────┐         ┌────────────────────┐
│                                   │         │                    │
│  IsatDock ──USB──→ ESP32-S3       │         │  ETOP API          │
│    ↕ (RJ11/POTS)                  │  HTTPS  │  isat.telredsat.top│
│  AP200D ──────────────────────────│────────→│  Asterisk          │
│    (FXO→SIP)                      │         │                    │
└───────────────────────────────────┘         └────────────────────┘
```

---

## Componentes Necesarios

| Componente | Propósito | Cantidad |
|------------|-----------|----------|
| IsatDock 2 Pro | Comunicación satelital | 1 |
| ESP32-S3 DevKit | Adaptador de comandos AT | 1 |
| ADDPAC AP200D | Gateway FXO→SIP | 1 |
| Cable USB (Type-A a Micro/B) | ESP32 ↔ IsatDock | 1 |
| Cable RJ11 | IsatDock ↔ AP200D | 1 |
| Cable Ethernet | AP200D ↔ Red | 1 |
| Módulo WiFi (opcional) | Internet para ESP32 | 1 |

---

## Conexiones Físicas

```
┌─────────────────────────────────────────────────────────────┐
│                     OFICINA REMOTA                          │
│                                                             │
│  ┌──────────────┐     USB      ┌──────────────┐            │
│  │              │◄────────────►│              │            │
│  │   IsatDock   │              │   ESP32-S3   │            │
│  │   2 Pro      │              │   DevKit     │            │
│  │              │              │              │            │
│  └──────┬───────┘              └──────────────┘            │
│         │                                                   │
│         │ RJ11 (POTS/FXS)                                   │
│         │                                                   │
│  ┌──────▼───────┐     Ethernet  ┌──────────────┐           │
│  │              │◄─────────────►│              │           │
│  │  ADDPAC      │              │   Router/    │           │
│  │  AP200D      │              │   Switch     │           │
│  │  (FXO)      │              │              │           │
│  └──────────────┘              └──────┬───────┘           │
│                                        │                   │
│                                        │ Internet          │
│                                        ▼                   │
│                                 ┌──────────────┐           │
│                                 │  isat.telred │           │
│                                 │  sat.top     │           │
│                                 └──────────────┘           │
└─────────────────────────────────────────────────────────────┘
```

---

## Paso 1: Generar API Key (Desde ETOP Central)

### Opción A: Usar curl

```bash
# 1. Login para obtener JWT token
curl -X POST https://isat.telredsat.top/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@etop.local","password":"Admin123!"}'

# Copiar el accessToken de la respuesta

# 2. Generar API key para el dispositivo
curl -X POST https://isat.telredsat.top/api/remote-adapters/generate-key \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer TU_JWT_TOKEN" \
  -d '{"deviceId":"esp32-remote-office-001"}'
```

### Opción B: Usar PowerShell

```powershell
# 1. Login
$loginBody = '{"email":"admin@etop.local","password":"Admin123!"}'
$loginResp = Invoke-RestMethod -Uri "https://isat.telredsat.top/api/auth/login" -Method POST -ContentType "application/json" -Body $loginBody
$token = $loginResp.accessToken

# 2. Generar API key
$deviceBody = '{"deviceId":"esp32-remote-office-001"}'
$headers = @{ "Authorization" = "Bearer $token"; "Content-Type" = "application/json" }
$keyResp = Invoke-RestMethod -Uri "https://isat.telredsat.top/api/remote-adapters/generate-key" -Method POST -Headers $headers -Body $deviceBody

Write-Output "API Key: $($keyResp.apiKey)"
```

### Respuesta Esperada

```json
{
  "success": true,
  "deviceId": "esp32-remote-office-001",
  "apiKey": "etop-remote-RkEHTfHEpwYOKFJ36RbhdONzXMZs41bd"
}
```

**Guarda esta API key. La necesitarás para configurar el ESP32.**

---

## Paso 2: Configurar ESP32-S3 Firmware

### 2.1 Instalar PlatformIO

1. Instalar [VS Code](https://code.visualstudio.com/)
2. Instalar extensión **PlatformIO IDE**
3. Reiniciar VS Code

### 2.2 Abrir el Proyecto

```
File → Open Folder → firmware/etop-remote-adapter/
```

### 2.3 Editar configuración

Abrir `include/config.h` y actualizar:

```cpp
// ============================================
// CONFIGURACIÓN WiFi
// ============================================
#define WIFI_SSID "TU_WIFI_SSID"           // ← Tu nombre de WiFi
#define WIFI_PASSWORD "TU_WIFI_PASSWORD"   // ← Tu contraseña de WiFi

// ============================================
// CONFIGURACIÓN API
// ============================================
#define ETOP_API_HOST "isat.telredsat.top"
#define ETOP_API_PORT 443
#define ETOP_API_USE_SSL true
#define ETOP_API_BASE_URL "https://isat.telredsat.top"

// ============================================
// IDENTIFICADOR DEL DISPOSITIVO
// ============================================
#define DEVICE_ID "esp32-remote-office-001"  // ← Identificador único
#define API_KEY "etop-remote-RkEHTfHEpwYOKFJ36RbhdONzXMZs41bd"  // ← Tu API key
```

### 2.4 Compilar y Flashear

1. Conectar ESP32-S3 por USB
2. En PlatformIO:
   - **Upload** → Flashear firmware
   - **Serial Monitor** → Ver logs (115200 baud)

### 2.5 Verificar

En el Serial Monitor deberías ver:

```
========================================
   ETOP Remote Adapter v1.0.0
   ESP32-S3 Firmware
========================================

[INIT] Initializing serial connection to IsatDock...
[INIT] Serial connection established
[INIT] Connecting to WiFi...
[INIT] WiFi connected
[INIT] Initializing API client...
[INIT] API client initialized
[INIT] Registering adapter with API...
[API] POST https://isat.telredsat.top/api/remote-adapters/register
[INIT] Adapter registered successfully
[INIT] ========================================
[INIT] ETOP Remote Adapter Ready!
[INIT] ========================================
```

---

## Paso 3: Configurar ADDPAC AP200D

### 3.1 Conexión de Consola

1. Conectar cable de consola (RJ45) del AP200D a tu PC
2. Abrir terminal emulator:
   - **PuTTY** o **Tera Term**
   - **Serial**, COM port del adaptador
   - **9600 baud, 8N1**

### 3.2 Entrar en Modo Configuración

```
enable
configure terminal
```

### 3.3 Configurar Voice Service

```
voice service voip
 fax protocol bypass
 fax rate 9600
 h323 call start fast
 exit
```

### 3.4 Configurar Puerto FXO (conectado a IsatDock)

```
voice-port 0/0
 connection plar 1000
 impedance complex1
 high-dtmf-gain -7
 caller-id enable
 exit
```

### 3.5 Configurar Dial Peers

```
! POTS - Puerto FXO
dial-peer voice 0 pots
 destination-pattern .T
 port 0/0
 preference 1
 exit

! VoIP - Ruta a Asterisk Central
dial-peer voice 1000 voip
 destination-pattern .T
 session target ipv4:TU_IP_ASTERISK    ← IP del Asterisk central
 session protocol sip
 codec g711alaw
 dtmf-relay rtp-2833
 no vad
 exit
```

### 3.6 Configurar SIP

```
sip-ua
 user-register
 sip-server ipv4:TU_IP_ASTERISK    ← IP del Asterisk central
 sip-username addpac_isatdock
 sip-password TU_PASSWORD_SIP
 retry-counter 3
 exit
```

### 3.7 Configurar Red

```
interface eth0
 ip address 192.168.10.22 255.255.255.0    ← IP del AP200D
 no shutdown
 exit
```

### 3.8 Guardar Configuración

```
write memory
```

---

## Paso 4: Configurar Asterisk Central (192.168.10.15)

### 4.0 Opción Rápida - Script Automático

```bash
# SSH al servidor Asterisk
ssh root@192.168.10.15

# Ejecutar script de configuración
bash /path/to/setup_asterisk.sh
```

El script te pedirá:
- IP pública del AP200D remoto
- Contraseña SIP

### 4.1 Configuración Manual

Si prefieres configurar manualmente, editar estos archivos en el servidor Asterisk:

#### Archivo: `/etc/asterisk/pjsip_custom.conf`

Agregar al final:

```ini
; ============================================
; AP200D Remoto - Oficina
; ============================================

[addpac_isatdock_remote]
type=endpoint
transport=0.0.0.0-udp
context=from-pstn
disallow=all
allow=ulaw,alaw,gsm,g726,g722
aors=addpac_isatdock_remote
send_connected_line=no
rtp_keepalive=0
language=es
outbound_auth=addpac_isatdock_remote
user_eq_phone=no
t38_udptl=no
t38_udptl_ec=none
fax_detect=no
trust_id_inbound=no
t38_udptl_nat=no
direct_media=no
rtp_symmetric=yes
dtmf_mode=rfc4733

[addpac_isatdock_remote]
type=auth
auth_type=userpass
username=addpac_isatdock
password=TU_PASSWORD_SIP

[addpac_isatdock_remote]
type=aor
max_contacts=1
remove_existing=yes
default_expiration=120
minimum_expiration=60
maximum_expiration=3600
authenticate_qualify=no
qualify_frequency=60
qualify_timeout=5000
remove_existing=yes

[addpac_isatdock_remote]
type=identify
match=IP_PUBLICA_DEL_AP200D/32
```

#### Archivo: `/etc/asterisk/extensions_custom.conf`

Agregar al final:

```ini
; ============================================
; Contexto para llamadas entrantes del AP200D Remoto
; ============================================

[from-trunk-pjsip-addpac_isatdock_remote]
include => from-trunk-pjsip-addpac_isatdock_remote-custom

exten => _X.,n,NoOp(Incoming call from remote AP200D: ${EXTEN})
exten => _X.,n,Set(CALLERID(name)=Remote-${CALLERID(num)})
exten => _X.,n,Goto(from-pstn,${EXTEN},1)
```

### 4.2 Recargar Asterisk

```bash
# Opción 1: Desde línea de comandos
asterisk -rx "core reload"

# Opción 2: Desde consola Asterisk
asterisk -r
> core reload
> exit

# Opción 3: Reiniciar servicio
systemctl restart asterisk
```

### 4.3 Verificar Registro

```bash
# Ver contactos registrados
asterisk -rx "pjsip show contacts"

# Ver trunks activos
asterisk -rx "pjsip show endpoints"

# Ver estado específico del trunk
asterisk -rx "pjsip show endpoint addpac_isatdock_remote"
```

Deberías ver algo como:

```
Endpoint:  addpac_isatdock_remote                     Not in use
AOR:       addpac_isatdock_remote                      1
Contact:   sip:addpac_isatdock@IP_PUBLICA:5060    Avail
```

---

## Paso 5: Agregar Dispositivo en ETOP

1. Login a ETOP Web UI (`https://isat.telredsat.top`)
2. Ir a **Devices** → **Add Device**
3. Completar:
   - **Device Name**: IsatDock Oficina Remota
   - **Serial Number**: (número de serie del IsatDock)
   - **Model**: IsatDock 2 Pro
   - **Adapter**: Seleccionar el adaptador remoto
4. Guardar

---

## Paso 5: Verificar Conexión

### 5.1 Verificar ESP32 en ETOP

1. Ir a **Devices** en ETOP Web UI
2. El dispositivo debería aparecer con estado **Online**
3. Verificar que la telemetría se actualiza (RSSI, GPS, etc.)

### 5.2 Verificar AP200D

En la consola del AP200D:

```
show sip-ua registration status
```

Debería mostrar:
```
Registration state: Registered
```

### 5.3 Probar Llamada

1. Desde ETOP Web UI, seleccionar el dispositivo remoto
2. Marcar un número
3. Verificar que la llamada pasa por el AP200D

---

## Troubleshooting

### ESP32 no conecta WiFi

- Verificar SSID y password en `config.h`
- Verificar que el ESP32 está en rango del WiFi
- Serial Monitor mostrará errores de conexión

### ESP32 no registra en API

- Verificar que `https://isat.telredsat.top` es accesible
- Verificar API key en `config.h`
- Verificar logs en Serial Monitor

### No hay audio

- Verificar cable RJ11 entre IsatDock y AP200D
- Verificar que el puerto FXO está configurado correctamente
- Verificar SIP registration del AP200D

### Llamada no conecta

- Verificar que Asterisk tiene el trunk configurado
- Verificar que la IP del AP200D es correcta
- Verificar firewall/red

---

## API Endpoints

| Endpoint | Método | Auth | Descripción |
|----------|--------|------|-------------|
| `/api/remote-adapters/register` | POST | API Key | Registrar adaptador |
| `/api/remote-adapters/heartbeat` | POST | API Key | Heartbeat |
| `/api/remote-adapters/{id}/commands` | GET | API Key | Poll comandos |
| `/api/remote-adapters/{id}/telemetry` | POST | API Key | Push telemetría |
| `/api/remote-adapters/generate-key` | POST | JWT | Generar API key |
| `/api/remote-adapters` | GET | JWT | Listar adaptadores |

---

## Estructura de Archivos

```
firmware/
├── etop-remote-adapter/          # Firmware ESP32-S3
│   ├── platformio.ini
│   ├── include/
│   │   ├── config.h              # ← Editar este archivo
│   │   ├── serial_handler.h
│   │   ├── api_client.h
│   │   ├── wifi_manager.h
│   │   ├── telemetry.h
│   │   └── command_queue.h
│   └── src/
│       ├── main.cpp
│       ├── serial_handler.cpp
│       ├── api_client.cpp
│       ├── wifi_manager.cpp
│       ├── telemetry.cpp
│       └── command_queue.cpp
├── addpac-ap200d-config.txt      # Configuración AP200D
└── REMOTE_OFFICE_SETUP.md        # Esta documentación
```
