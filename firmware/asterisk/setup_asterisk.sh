#!/bin/bash
# ============================================
# Script para configurar Asterisk - AP200D Remoto
# Ejecutar en el servidor Asterisk (Proxmox)
# ============================================
# El AP200D se registra HACIAS Asterisk via Internet
# No necesita IP pública — usa type=registration
# ============================================

set -e

echo "=========================================="
echo " Configuración Asterisk - AP200D Remoto"
echo "=========================================="
echo ""

# Verificar que se ejecuta como root
if [ "$EUID" -ne 0 ]; then
    echo "Error: Ejecutar como root"
    exit 1
fi

# Backup de configuración actual
echo "1. Creando backup de configuración..."
cp /etc/asterisk/pjsip_custom.conf /etc/asterisk/pjsip_custom.conf.bak.$(date +%Y%m%d) 2>/dev/null || true
cp /etc/asterisk/extensions_custom.conf /etc/asterisk/extensions_custom.conf.bak.$(date +%Y%m%d) 2>/dev/null || true
echo "   Backup creado"

# Verificar si ya existe configuración remota
if grep -q "addpac_isatdock_remote" /etc/asterisk/pjsip_custom.conf; then
    echo ""
    echo "⚠️  Ya existe configuración para AP200D remoto"
    echo "   ¿Deseas sobrescribir? (s/n)"
    read -r response
    if [ "$response" != "s" ]; then
        echo "Cancelado"
        exit 0
    fi
    # Eliminar configuración anterior
    sed -i '/; AP200D Remoto/,/; End AP200D Remoto/d' /etc/asterisk/pjsip_custom.conf
fi

# Solicitar contraseña SIP
echo ""
echo "2. Configuración del AP200D remoto"
echo "   ¿Cuál es la contraseña SIP para el AP200D?"
read -r SIP_PASSWORD

if [ -z "$SIP_PASSWORD" ]; then
    echo "Error: Contraseña SIP es requerida"
    exit 1
fi

# Agregar configuración PJSIP (sin type=identify, con type=registration)
echo ""
echo "3. Agregando configuración PJSIP (SIN IP pública)..."

cat >> /etc/asterisk/pjsip_custom.conf << EOF

; ============================================
; AP200D Remoto - Oficina (Behind NAT)
; El AP200D se registra HACIAS Asterisk via Internet
; No necesita IP pública
; End AP200D Remoto
; ============================================

[addpac_isatdock_remote]
type=endpoint
transport=0.0.0.0-udp
context=from-pstn
disallow=all
allow=ulaw,alaw,gsm,g726,g722
aors=addpac_isatdock_remote
send_connected_line=no
rtp_keepalive=30
language=es
outbound_auth=addpac_isatdock_remote
user_eq_phone=no
t38_udptl=no
t38_udptl_ec=none
fax_detect=no
trust_id_inbound=yes
t38_udptl_nat=no
direct_media=no
rtp_symmetric=yes
rewrite_contact=yes
force_rport=yes
dtmf_mode=rfc4733

[addpac_isatdock_remote]
type=auth
auth_type=userpass
username=addpac_isatdock
password=${SIP_PASSWORD}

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
type=registration
server=0.0.0.0
auth_user=addpac_isatdock
auth_password=${SIP_PASSWORD}
client_uri=sip:addpac_isatdock@0.0.0.0
contact_user=addpac_isatdock
expiration=120
retry_interval=60
forbidden_retry_interval=30
max_retries=10
transport=0.0.0.0-udp
EOF

echo "   Configuración PJSIP agregada (sin type=identify)"

# Agregar configuración de extensiones
echo ""
echo "4. Agregando configuración de extensiones..."

cat >> /etc/asterisk/extensions_custom.conf << EOF

; ============================================
; Contexto para llamadas entrantes del AP200D Remoto
; End AP200D Remoto
; ============================================

[from-trunk-pjsip-addpac_isatdock_remote]
include => from-trunk-pjsip-addpac_isatdock_remote-custom

exten => _X.,n,NoOp(Incoming call from remote AP200D: \${EXTEN})
exten => _X.,n,Set(CALLERID(name)=Remote-\${CALLERID(num)})
exten => _X.,n,Goto(from-pstn,\${EXTEN},1)
EOF

echo "   Configuración de extensiones agregada"

# Recargar Asterisk
echo ""
echo "5. Recargando configuración de Asterisk..."
asterisk -rx "core reload" 2>/dev/null || systemctl reload asterisk
echo "   Asterisk recargado"

# Verificar registro
echo ""
echo "6. Verificando estado del trunk..."
sleep 3
echo "   Estado de contactos:"
asterisk -rx "pjsip show contacts" 2>/dev/null | grep -A5 "addpac_isatdock_remote" || echo "   Esperando registro del AP200D..."
echo ""
echo "   Estado de registrations:"
asterisk -rx "pjsip show registrations" 2>/dev/null | grep -A5 "addpac_isatdock_remote" || echo "   Sin registros aún"

echo ""
echo "=========================================="
echo " Configuración completada"
echo "=========================================="
echo ""
echo "El AP200D se registrará automáticamente cuando:"
echo "1. Tenga Internet"
echo "2. Esté configurado con el mismo SIP username/password"
echo "3. Apunte su SIP server a: $(hostname -I | awk '{print $1}')"
echo ""
echo "Verificar registro:"
echo "  asterisk -rx 'pjsip show contacts'"
echo "  asterisk -rx 'pjsip show registrations'"
echo ""
echo "Probar llamada:"
echo "  Desde ETOP Web UI → Seleccionar dispositivo → Marcar"
echo ""
