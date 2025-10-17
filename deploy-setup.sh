#!/bin/bash

# Script de configuración para despliegue en VPS
# Ejecutar como root o con sudo

echo "=== Configurando Umbraco Headless en VPS ==="

# Crear directorio para la base de datos
echo "Creando directorio para base de datos..."
mkdir -p /var/www/umbraco-app/data
chown -R www-data:www-data /var/www/umbraco-app/data
chmod 755 /var/www/umbraco-app/data

# Crear directorio para logs
echo "Creando directorio para logs..."
mkdir -p /var/log/umbraco
chown -R www-data:www-data /var/log/umbraco
chmod 755 /var/log/umbraco

# Crear archivo de base de datos SQLite vacío
echo "Creando archivo de base de datos SQLite..."
touch /var/www/umbraco-app/data/umbraco.db
chown www-data:www-data /var/www/umbraco-app/data/umbraco.db
chmod 664 /var/www/umbraco-app/data/umbraco.db

# Configurar permisos del directorio de la aplicación
echo "Configurando permisos de la aplicación..."
chown -R www-data:www-data /var/www/umbraco-app/LPSC_UMBRACO/
chmod -R 755 /var/www/umbraco-app/LPSC_UMBRACO/

# Crear archivo de servicio systemd
echo "Creando servicio systemd..."
cat > /etc/systemd/system/umbraco-headless.service << EOF
[Unit]
Description=Umbraco Headless API
After=network.target

[Service]
Type=notify
User=www-data
Group=www-data
WorkingDirectory=/var/www/umbraco-app/LPSC_UMBRACO/LPSC.UmbracoHeadless
ExecStart=/usr/bin/dotnet run --environment Production
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=umbraco-headless
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:3177

[Install]
WantedBy=multi-user.target
EOF

# Recargar systemd y habilitar el servicio
systemctl daemon-reload
systemctl enable umbraco-headless.service

echo "=== Configuración completada ==="
echo "Para iniciar el servicio: systemctl start umbraco-headless"
echo "Para ver el estado: systemctl status umbraco-headless"
echo "Para ver logs: journalctl -u umbraco-headless -f"
