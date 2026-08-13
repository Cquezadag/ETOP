#!/bin/bash
# ============================================
# Script para configurar Asterisk - AP200D Remoto
# Ejecutar en el servidor Asterisk (192.168.10.15)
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
cp /etc/asterisk/pjsip_custom.conf /etc/asterisk/pjsip_custom.conf.bak.$(date +%Y%m%d)
cp /etc/asterisk/extensions_custom.conf /etc/asterisk/extensions_custom.conf.bak.$(date +%Y%m%d)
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
fi

# Solicitar IP pública del AP200D
echo ""
echo "2. Configuración del AP200D remoto"
echo "   ¿Cuál es la IP pública del AP200D remoto?"
read -r AP200D_IP

if [ -z "$AP200D_IP" ]; then
    echo "Error: IP pública del AP200D es requerida"
    exit 1
fi

# Solicitar contraseña SIP
echo "   ¿Cuál es la contraseña SIP para el AP200D?"
read -r SIP_PASSWORD

if [ -z "$SIP_PASSWORD" ]; then
    echo "Error: Contraseña SIP es requerida"
    exit 1
fi

# Agregar configuración PJSIP
echo ""
echo "3. Agregando configuración PJSIP..."

cat >> /etc/asterisk/pjsip_custom.conf << EOF

; ============================================
; AP200D Remoto - Oficina (Auto-generado)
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
type=identify
match=${AP200D_IP}/32
EOF

echo "   Configuración PJSIP agregada"

# Agregar configuración de extensiones
echo ""
echo "4. Agregando configuración de extensiones..."

cat >> /etc/asterisk/extensions_custom.conf << EOF

; ============================================
; Contexto para llamadas entrantes del AP200D Remoto (Auto-generado)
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
asterisk -rx "pjsip show contacts" 2>/dev/null | grep -A5 "addpac_isatdock_remote" || echo "   Esperando registro del AP200D..."

echo ""
echo "=========================================="
echo " Configuración completada"
echo "=========================================="
echo ""
echo "Próximos pasos:"
echo "1. Configurar el AP200D con esta IP: $(hostname -I | awk '{print $1}')"
echo "2. Verificar registro: asterisk -rx 'pjsip show contacts'"
echo "3. Probar llamada desde el AP200D"
echo ""
