#!/bin/bash
# Deploy completo para Linux (systemd + Nginx + Let's Encrypt)
#
# Uso: ./deploy-production.sh <admin-api-key> <jwt-key> <domain> <email>

set -e

# ─────────────────────────────────────────────────────────────────
# Configurações
# ─────────────────────────────────────────────────────────────────

ADMIN_API_KEY="${1:-GERE-CHAVE-FORTE-AQUI}"
JWT_SECURITY_KEY="${2:-}"
DOMAIN="${3:-localhost}"
EMAIL="${4:-admin@example.com}"

PROJECT_PATH="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PROJECT_FILE="$PROJECT_PATH/SitePecasEletricas.csproj"
PUBLISH_DIR="$PROJECT_PATH/bin/Release/net8.0/publish"
SERVICE_USER="sitepecas"
INSTALL_PATH="/opt/sitepecas"

echo "════════════════════════════════════════════════════════════════"
echo "🚀 DEPLOY PRODUÇÃO - LINUX (Systemd + Nginx + Let's Encrypt)"
echo "════════════════════════════════════════════════════════════════"
echo ""

# ─────────────────────────────────────────────────────────────────
# 1. Build Release
# ─────────────────────────────────────────────────────────────────

echo "🔨 Build release..."
cd "$PROJECT_PATH"
dotnet build "$PROJECT_FILE" -c Release --nologo -v minimal

echo "📦 Publish..."
rm -rf "$PUBLISH_DIR"
dotnet publish "$PROJECT_FILE" -c Release -o "$PUBLISH_DIR" --nologo -v minimal

echo "✓ Build completo"
echo ""

# ─────────────────────────────────────────────────────────────────
# 2. Gerar JWT key
# ─────────────────────────────────────────────────────────────────

if [ -z "$JWT_SECURITY_KEY" ]; then
    echo "🔐 Gerando chave JWT..."
    JWT_SECURITY_KEY=$(head -c 32 /dev/urandom | base64)
    echo "✓ Chave gerada"
fi

echo ""

# ─────────────────────────────────────────────────────────────────
# 3. Criar usuário e diretórios
# ─────────────────────────────────────────────────────────────────

echo "👤 Configurando usuário e permissões..."

if ! id "$SERVICE_USER" &>/dev/null; then
    sudo useradd -r -s /bin/bash "$SERVICE_USER"
    echo "✓ Usuário criado: $SERVICE_USER"
fi

sudo mkdir -p "$INSTALL_PATH"
sudo cp -r "$PUBLISH_DIR"/* "$INSTALL_PATH/"
sudo mkdir -p "$INSTALL_PATH/logs"
sudo mkdir -p "$INSTALL_PATH/data"
sudo chown -R "$SERVICE_USER:$SERVICE_USER" "$INSTALL_PATH"
sudo chmod -R 755 "$INSTALL_PATH"

echo "✓ Arquivos instalados em $INSTALL_PATH"
echo ""

# ─────────────────────────────────────────────────────────────────
# 4. Atualizar configurações
# ─────────────────────────────────────────────────────────────────

echo "⚙️  Atualizando configurações..."

SETTINGS_FILE="$INSTALL_PATH/appsettings.Production.json"

if [ -f "$SETTINGS_FILE" ]; then
    # Atualiza Admin key e JWT key (usando sed para simplicidade)
    sudo sed -i "s|\"ApiKey\": \".*\"|\"ApiKey\": \"$ADMIN_API_KEY\"|" "$SETTINGS_FILE"
    sudo sed -i "s|\"SecurityKey\": \".*\"|\"SecurityKey\": \"$JWT_SECURITY_KEY\"|" "$SETTINGS_FILE"
    echo "✓ Configurações atualizadas"
fi

echo ""

# ─────────────────────────────────────────────────────────────────
# 5. Criar/atualizar systemd service
# ─────────────────────────────────────────────────────────────────

echo "🔧 Configurando serviço systemd..."

sudo tee /etc/systemd/system/sitepecas.service > /dev/null <<EOF
[Unit]
Description=SitePecasEletricas ASP.NET Core Application
After=network.target

[Service]
Type=notify
User=$SERVICE_USER
Group=$SERVICE_USER
WorkingDirectory=$INSTALL_PATH
ExecStart=/usr/bin/dotnet SitePecasEletricas.dll
Restart=always
RestartSec=10
SyslogIdentifier=sitepecas
Environment="ASPNETCORE_ENVIRONMENT=Production"
Environment="ASPNETCORE_URLS=http://127.0.0.1:5212"

[Install]
WantedBy=multi-user.target
EOF

sudo systemctl daemon-reload
sudo systemctl enable sitepecas
echo "✓ Serviço registrado: sitepecas"

echo ""

# ─────────────────────────────────────────────────────────────────
# 6. Configurar Nginx reversa proxy
# ─────────────────────────────────────────────────────────────────

if [ -n "$DOMAIN" ] && [ "$DOMAIN" != "localhost" ]; then
    echo "🌐 Configurando Nginx reverse proxy para $DOMAIN..."
    
    sudo tee /etc/nginx/sites-available/sitepecas > /dev/null <<EOF
upstream sitepecas_backend {
    server 127.0.0.1:5212;
}

server {
    listen 80;
    server_name $DOMAIN;
    
    location / {
        proxy_pass http://sitepecas_backend;
        proxy_http_version 1.1;
        proxy_set_header Upgrade \$http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host \$host;
        proxy_set_header X-Real-IP \$remote_addr;
        proxy_set_header X-Forwarded-For \$proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto \$scheme;
        proxy_buffer_size 128k;
        proxy_buffers 4 256k;
        proxy_busy_buffers_size 256k;
    }
}
EOF
    
    sudo ln -sf /etc/nginx/sites-available/sitepecas /etc/nginx/sites-enabled/
    sudo nginx -s reload
    
    echo "✓ Nginx configurado"
    echo ""
    
    # ─────────────────────────────────────────────────────────────────
    # 7. Setup HTTPS com certbot
    # ─────────────────────────────────────────────────────────────────
    
    if command -v certbot &> /dev/null; then
        echo "🔒 Solicitando certificado Let's Encrypt..."
        sudo certbot certonly --nginx -d "$DOMAIN" --email "$EMAIL" --agree-tos --no-eff-email -n
        echo "✓ Certificado instalado"
    else
        echo "⚠️  certbot não encontrado. Execute manualmente:"
        echo "    sudo apt-get install certbot python3-certbot-nginx"
        echo "    sudo certbot certonly --nginx -d $DOMAIN"
    fi
fi

echo ""

# ─────────────────────────────────────────────────────────────────
# 8. Iniciar aplicação
# ─────────────────────────────────────────────────────────────────

echo "▶️  Iniciando aplicação..."
sudo systemctl start sitepecas
sleep 2

if sudo systemctl is-active --quiet sitepecas; then
    echo "✓ Aplicação iniciada com sucesso"
else
    echo "❌ Erro ao iniciar. Verifique:"
    echo "    sudo journalctl -u sitepecas -n 20"
fi

echo ""

# ─────────────────────────────────────────────────────────────────
# 9. Resumo final
# ─────────────────────────────────────────────────────────────────

echo "════════════════════════════════════════════════════════════════"
echo "✓ DEPLOY COMPLETO"
echo "════════════════════════════════════════════════════════════════"
echo ""
echo "📋 Resumo:"
echo "  URL: http://$DOMAIN"
echo "  Admin Key: ${ADMIN_API_KEY:0:20}..."
echo "  JWT Key: ${JWT_SECURITY_KEY:0:20}..."
echo "  Direto em: $INSTALL_PATH"
echo "  Serviço: sitepecas.service"
echo ""
echo "🔐 Guarde essas chaves em local seguro!"
echo ""
echo "Comandos úteis:"
echo "  sudo systemctl status sitepecas   # Status"
echo "  sudo systemctl restart sitepecas  # Reiniciar"
echo "  sudo journalctl -u sitepecas -f   # Logs em tempo real"
