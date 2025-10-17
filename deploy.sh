#!/bin/bash

# Script de despliegue para Umbraco Headless
# Ejecutar desde el directorio del proyecto

echo "=== Iniciando despliegue de Umbraco Headless ==="

# Variables
VPS_HOST="31.220.20.167"
VPS_USER="root"  # Ajustar según tu usuario
VPS_PATH="/var/www/umbraco-app/LPSC_UMBRACO"
LOCAL_PROJECT_PATH="."

echo "Compilando proyecto..."
dotnet publish -c Release -o ./publish

echo "Creando archivo comprimido..."
tar -czf umbraco-deploy.tar.gz -C ./publish .

echo "Subiendo archivos al VPS..."
scp umbraco-deploy.tar.gz $VPS_USER@$VPS_HOST:/tmp/
scp appsettings.Production.json $VPS_USER@$VPS_HOST:/tmp/
scp deploy-setup.sh $VPS_USER@$VPS_HOST:/tmp/

echo "Ejecutando configuración en el VPS..."
ssh $VPS_USER@$VPS_HOST << 'EOF'
    echo "Deteniendo servicio si está ejecutándose..."
    systemctl stop umbraco-headless || true
    
    echo "Extrayendo archivos..."
    cd $VPS_PATH
    tar -xzf /tmp/umbraco-deploy.tar.gz
    
    echo "Copiando configuración de producción..."
    cp /tmp/appsettings.Production.json ./LPSC.UmbracoHeadless/
    
    echo "Ejecutando script de configuración..."
    chmod +x /tmp/deploy-setup.sh
    /tmp/deploy-setup.sh
    
    echo "Iniciando servicio..."
    systemctl start umbraco-headless
    
    echo "Verificando estado del servicio..."
    systemctl status umbraco-headless
    
    echo "Limpiando archivos temporales..."
    rm -f /tmp/umbraco-deploy.tar.gz /tmp/appsettings.Production.json /tmp/deploy-setup.sh
EOF

echo "Limpiando archivos locales..."
rm -rf ./publish
rm -f umbraco-deploy.tar.gz

echo "=== Despliegue completado ==="
echo "La aplicación debería estar disponible en: http://31.220.20.167"
echo "Puerto interno: 3177 (HTTP) y 44323 (HTTPS)"
echo "Para verificar logs: ssh $VPS_USER@$VPS_HOST 'journalctl -u umbraco-headless -f'"
