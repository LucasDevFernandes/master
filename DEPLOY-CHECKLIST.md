# Checklist de Deploy Economico

Perfis prontos:

1. IIS (Windows): `deploy/iis/deploy-iis.ps1`
2. Linux systemd: `deploy/linux/deploy-linux.sh`
3. IIS SSL: `deploy/iis/SSL-CHECKLIST.md`
4. Nginx HTTPS: `deploy/linux/nginx-sitepecaseletricas.conf`
5. Linux monitor: `deploy/linux/monitor.sh`
6. Linux backup: `deploy/linux/backup-sqlite.sh`
7. IIS monitor: `deploy/iis/monitor.ps1`
8. IIS backup: `deploy/iis/backup-sqlite.ps1`
9. IIS go-live: `deploy/iis/go-live-iis.ps1`
10. Linux go-live: `deploy/linux/go-live-linux.sh`
11. Guia rapido de go-live: `deploy/GO-LIVE-15MIN.md`

## 1. Preparar ambiente de producao

1. Definir ambiente para Production.
2. Garantir .NET 8 instalado no servidor.
3. Copiar projeto publicado para o servidor.

## 2. Seguranca minima obrigatoria

1. Trocar a chave `Admin:ApiKey` em `appsettings.Production.json`.
2. Nao expor endpoint admin para internet sem protecao adicional.
3. Usar HTTPS no dominio final.

## 3. Configuracao de dados

1. Verificar `ConnectionStrings:DefaultConnection`.
2. Confirmar arquivo `data/offers.csv` presente para fallback.
3. Se usar parceiro real, configurar `ExternalCatalogApi`.

## 4. Publicacao

1. Gerar build de publicacao:

```bash
dotnet publish -c Release -o ./publish
```

2. Iniciar aplicacao em producao:

```bash
set ASPNETCORE_ENVIRONMENT=Production
dotnet SitePecasEletricas.dll
```

## 5. Validacao apos deploy

1. Abrir `/` e confirmar tela inicial.
2. Abrir `/swagger` (se permitido no ambiente).
3. Testar `POST /api/parts/search`.
4. Testar `POST /api/admin/refresh-now` com header `X-Admin-Key`.

## 6. Operacao de baixo custo

1. Manter refresh em 6 horas inicialmente.
2. Rodar com SQLite enquanto volume estiver baixo.
3. Ativar API externa apenas quando houver parceiro confiavel.
4. Revisar logs 1 vez por dia.

## 7. Monitoramento minimo

1. Monitorar disponibilidade da home e da busca.
2. Alertar se refresh falhar repetidamente.
3. Fazer backup diario do arquivo de banco SQLite.
