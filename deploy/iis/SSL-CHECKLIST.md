# Checklist rapido de SSL no IIS

## 1. Preparacao

1. Confirmar dominio apontando para o IP do servidor.
2. Garantir porta 443 liberada no firewall.
3. Garantir que o site no IIS ja responde em HTTP.

## 2. Certificado

1. Importar certificado valido no servidor (PFX ou via ACME).
2. Abrir IIS Manager.
3. Ir em Server Certificates e verificar se o certificado aparece sem erro.

## 3. Bind HTTPS

1. Selecionar o site no IIS.
2. Abrir Bindings.
3. Adicionar binding HTTPS na porta 443.
4. Escolher o certificado correto.
5. Marcar SNI se houver mais de um site no mesmo IP.

## 4. Redirecionar HTTP para HTTPS

1. Instalar URL Rewrite (se ainda nao tiver).
2. Criar regra de redirect permanente 301 de HTTP para HTTPS.

Regra simples sugerida:

1. Condicao: {HTTPS} off
2. Acao: Redirect para https://{HTTP_HOST}/{R:1}
3. Tipo: Permanent (301)

## 5. Validacoes

1. Abrir o dominio em https e confirmar cadeado valido.
2. Validar redirecionamento automatico de http para https.
3. Testar endpoints principais:
   1. /
   2. /api/parts/search
   3. /api/admin/refresh-now com header X-Admin-Key

## 6. Boas praticas

1. Renovar certificado antes do vencimento.
2. Desabilitar protocolos antigos no servidor.
3. Monitorar erros de handshake nos logs.
