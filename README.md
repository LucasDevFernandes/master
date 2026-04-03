# Site Pecas Eletricas - API + Web

Projeto MVP em ASP.NET Core Web API (.NET 8) com frontend web integrado para comparar pecas de bikes/motos eletricas com foco em compatibilidade tecnica e custo-beneficio.

## Objetivo deste MVP

- Filtrar apenas pecas tecnicamente compativeis
- Excluir ofertas ruins (dados incompletos ou baixa reputacao)
- Ordenar por score de custo-beneficio
- Persistir ofertas em banco SQLite local (baixo custo)
- Importar catalogo de fonte real via CSV
- Servir frontend web no mesmo backend
- Servir como base didatica (codigo com muitos comentarios)

## Requisitos

- .NET SDK 8.0

## Como executar

```bash
dotnet restore
dotnet run
```

Se o comando `dotnet` nao estiver no PATH do terminal atual no Windows, use:

```bash
"C:\Program Files\dotnet\dotnet.exe" run
```

## Configuracao de producao

- Arquivo pronto: `appsettings.Production.json`
- Checklist de deploy: `DEPLOY-CHECKLIST.md`
- Perfil IIS (Windows): `deploy/iis/README.md`
- Perfil Linux (systemd): `deploy/linux/README.md`
- SSL IIS (checklist): `deploy/iis/SSL-CHECKLIST.md`
- Nginx HTTPS (template): `deploy/linux/nginx-sitepecaseletricas.conf`
- Go-live 15 min: `deploy/GO-LIVE-15MIN.md`
- Comando unico IIS: `deploy/iis/go-live-iis.ps1`
- Comando unico Linux: `deploy/linux/go-live-linux.sh`

Checklist rapido antes de publicar:

- Definir segredos fortes via ambiente: `Admin__ApiKey` e `Jwt__SecurityKey`
- Confirmar dominio e HTTPS
- Revisar `wwwroot/ad-config.js` com seu `ad-client` e slots reais
- Revisar `wwwroot/ads.txt` com seu publisher real
- Validar `GET /api/health` e `GET /api/health/db`

Exemplo de variaveis no Windows (PowerShell):

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:Admin__ApiKey = "SUA_CHAVE_FORTE_AQUI"
dotnet run
```

Observacao: variavel de ambiente sobrescreve valores do arquivo de configuracao.

## Deploy rapido por ambiente

### Windows IIS

```powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\deploy-iis.ps1 -Port 8080
```

### VPS Linux

```bash
cd /caminho/do/projeto
chmod +x ./deploy/linux/deploy-linux.sh
./deploy/linux/deploy-linux.sh
```

### HTTPS no Linux com Nginx

```bash
sudo cp ./deploy/linux/nginx-sitepecaseletricas.conf /etc/nginx/sites-available/sitepecaseletricas
sudo ln -s /etc/nginx/sites-available/sitepecaseletricas /etc/nginx/sites-enabled/sitepecaseletricas
sudo nginx -t
sudo systemctl reload nginx
```

## Go-live em um comando

### IIS

```powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\go-live-iis.ps1 -AdminApiKey "SUA_CHAVE_FORTE_AQUI" -Port 8080
```

### Linux

```bash
./deploy/linux/go-live-linux.sh "SUA_CHAVE_FORTE_AQUI"
```

Com HTTPS imediato no Linux:

```bash
./deploy/linux/go-live-linux.sh "SUA_CHAVE_FORTE_AQUI" seudominio.com seu-email@dominio.com
```

## Kit de operacao pronto

- Health API: `GET /api/health`
- Health com banco: `GET /api/health/db`
- Linux monitor: `deploy/linux/monitor.sh`
- Linux backup: `deploy/linux/backup-sqlite.sh`
- Linux HTTPS automatico: `deploy/linux/setup-https-certbot.sh`
- IIS monitor: `deploy/iis/monitor.ps1`
- IIS backup: `deploy/iis/backup-sqlite.ps1`

## Interface web

Com a API rodando, abra no navegador:

- http://localhost:5212/

Nessa tela voce consegue:

- fazer buscas pela API
- simular espacos de anuncio para monetizacao

Observacao de seguranca: operacoes administrativas ficam apenas em `/admin.html` e exigem token JWT.

## Monetizacao (anuncios)

- Configuracao central de anuncios: `wwwroot/ad-config.js`
- Arquivo exigido por provedores: `wwwroot/ads.txt`
- Politica de privacidade: `wwwroot/privacy.html`

Antes do go-live, troque IDs de teste pelos IDs reais da sua conta de anuncios.

## Swagger

Com a API rodando, abra:

- http://localhost:5212/swagger (porta pode variar)

## Endpoints principais

- `POST /api/parts/search`
- `POST /api/admin/import-csv`
- `POST /api/admin/refresh-now`

Exemplo de body:

```json
{
  "pieceName": "controlador",
  "voltage": "48V",
  "power": "1000W",
  "connectorType": "xt60",
  "vehicleType": "bike",
  "maxPrice": 500
}
```

Exemplo de importacao CSV:

```json
{
  "csvPath": "data/offers.csv",
  "replaceExisting": true
}
```

## Seguranca admin (baixo custo)

Os endpoints administrativos exigem header de chave:

- Header: X-Admin-Key
- Valor default: trocar-esta-chave

Altere essa chave em appsettings.json antes de publicar.

## Fonte real inicial (CSV)

- Arquivo base: `data/offers.csv`
- Estrategia atual: importacao no startup quando banco estiver vazio
- Reimportacao manual: endpoint `POST /api/admin/import-csv`

## Integracao opcional via API externa

Configuracao em appsettings.json:

- ExternalCatalogApi.Enabled: true para ativar
- ExternalCatalogApi.BaseUrl: URL do parceiro
- ExternalCatalogApi.OffersPath: rota que retorna lista de ofertas
- ExternalCatalogApi.BearerToken: token opcional

Fluxo aplicado no refresh:

- tenta API externa primeiro
- se falhar ou retornar vazio, usa CSV fallback

## Atualizacao periodica de precos/catalogo

- Job em background ativo por padrao
- Intervalo padrao: 6 horas (RN-07)
- Configuravel em CatalogRefresh.IntervalHours

## Banco de dados

- Banco local: SQLite
- Arquivo gerado: `sitepecas.db`
- Connection string: `appsettings.json`

## Regras implementadas no backend

- RN-02: validacao tecnica (tensao, potencia, conector, tipo de veiculo)
- RN-03: normalizacao de dados (ex.: "48 volts" = "48V")
- RN-04: score de melhor oferta (preco + prazo + reputacao)
- RN-05: exclusao de resultados ruins
- RN-06: redirecionamento para loja de origem (botao no frontend)

## Estrutura principal

- `Controllers/PartsController.cs`: endpoint de busca
- `Controllers/AdminController.cs`: endpoint de importacao CSV
- `Controllers/AdminController.cs`: endpoints admin protegidos por chave
- `Services/PartSearchService.cs`: regras de negocio
- `Services/CatalogImportService.cs`: importador CSV -> SQLite
- `Services/CatalogRefreshService.cs`: refresh API externa + fallback CSV
- `Services/CatalogRefreshHostedService.cs`: job periodico (6h)
- `Services/ExternalCatalogApiService.cs`: cliente da API de parceiro
- `Data/AppDbContext.cs`: acesso ao banco
- `data/offers.csv`: fonte inicial de catalogo
- `wwwroot/`: frontend web (HTML/CSS/JS)

## Proximos passos sugeridos

- Adicionar hash/rotacao de chave admin
- Integrar um parceiro real no ExternalCatalogApi
- Adicionar cache para acelerar resposta
- Criar historico de preco por dia para analytics
