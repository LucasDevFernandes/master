using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using System.Text;
using Serilog;
using SitePecasEletricas.Options;
using SitePecasEletricas.Data;
using SitePecasEletricas.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, config) =>
{
    config.ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "SitePecasEletricas");
});

// Registramos controllers para habilitar endpoints baseados em classes Controller.

builder.Services.AddControllers();

// Cache em memoria para acelerar buscas repetidas
builder.Services.AddMemoryCache();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Rate limiting para reduzir abuso na API de busca.
var permitLimit = builder.Configuration.GetValue<int?>("RateLimiting:PermitLimit") ?? 60;
var windowSeconds = builder.Configuration.GetValue<int?>("RateLimiting:WindowSeconds") ?? 60;
var queueLimit = builder.Configuration.GetValue<int?>("RateLimiting:QueueLimit") ?? 0;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Max(1, permitLimit),
            Window = TimeSpan.FromSeconds(Math.Max(1, windowSeconds)),
            QueueLimit = Math.Max(0, queueLimit),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        });
    });
});

// Bind de configuracoes customizadas para seguranca e integracao de dados.
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.Configure<CatalogRefreshOptions>(builder.Configuration.GetSection(CatalogRefreshOptions.SectionName));
builder.Services.Configure<ExternalCatalogApiOptions>(builder.Configuration.GetSection(ExternalCatalogApiOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

// Registramos o contexto SQLite para persistir ofertas com custo baixo.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Registramos o servico de busca para injecao de dependencia.
// AddScoped significa: 1 instancia por requisicao HTTP.
builder.Services.AddScoped<IPartSearchService, PartSearchService>();
builder.Services.AddScoped<ICatalogImportService, CatalogImportService>();
builder.Services.AddScoped<ICatalogRefreshService, CatalogRefreshService>();
builder.Services.AddScoped<IPriceHistoryService, PriceHistoryService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ICacheService, CacheService>();

// HttpClient para consumo opcional de API externa de parceiro.
builder.Services.AddHttpClient<IExternalCatalogApiService, ExternalCatalogApiService>((sp, client) =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ExternalCatalogApiOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(Math.Max(5, options.TimeoutSeconds));
});

// Autenticacao JWT
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();
var adminOptions = builder.Configuration.GetSection(AdminOptions.SectionName).Get<AdminOptions>() ?? new AdminOptions();

if (builder.Environment.IsProduction())
{
    ValidateProductionSecrets(jwtOptions, adminOptions);
}

if (jwtOptions?.SecurityKey != null)
{
    var key = Encoding.UTF8.GetBytes(jwtOptions.SecurityKey);
    builder.Services.AddAuthentication("Bearer")
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtOptions.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
        });
}

// Job periodico para atualizar catalogo a cada intervalo configurado (default 6h).
builder.Services.AddHostedService<CatalogRefreshHostedService>();

// Swagger ajuda a testar e documentar a API no navegador durante o desenvolvimento.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("SitePecasEletricas iniciando. Ambiente={Environment} Versao=.NET{Version}",
    app.Environment.EnvironmentName,
    System.Environment.Version.ToString(3));

// Bootstrap da base: cria o banco automaticamente e importa o CSV inicial.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();
    var importService = services.GetRequiredService<ICatalogImportService>();

    // Para MVP barato, usamos EnsureCreated em vez de migracoes completas.
    dbContext.Database.EnsureCreated();

    // Se o banco estiver vazio, carregamos dados da fonte CSV local.
    if (!dbContext.PartOffers.Any())
    {
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var defaultCsvPath = Path.Combine(env.ContentRootPath, "data", "offers.csv");

        if (File.Exists(defaultCsvPath))
        {
            await importService.ImportFromCsvAsync(defaultCsvPath, replaceExisting: true);
        }
    }
}

// O pipeline abaixo define a ordem em que middlewares processam requisicoes.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/api/health");
    app.UseHsts();
}

app.UseForwardedHeaders();

// Redireciona HTTP para HTTPS.
app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd("X-XSS-Protection", "0");
    await next();
});

app.UseRateLimiter();

// Autenticacao
app.UseAuthentication();

// Permite servir o frontend estatico direto do mesmo backend.
app.UseDefaultFiles();
app.UseStaticFiles();

// Middleware de autorizacao (ficara mais util quando adicionarmos autenticacao).
app.UseAuthorization();

// Faz o mapeamento final dos controllers para rotas HTTP.
app.MapControllers();

// Inicializa a aplicacao.
app.Run();

static void ValidateProductionSecrets(JwtOptions? jwtOptions, AdminOptions adminOptions)
{
    if (jwtOptions is null)
    {
        throw new InvalidOperationException("Configuracao Jwt ausente em producao.");
    }

    if (string.IsNullOrWhiteSpace(jwtOptions.SecurityKey) ||
        jwtOptions.SecurityKey.Contains("GERE-UMA-CHAVE", StringComparison.OrdinalIgnoreCase) ||
        jwtOptions.SecurityKey.Contains("sua-chave", StringComparison.OrdinalIgnoreCase) ||
        Encoding.UTF8.GetByteCount(jwtOptions.SecurityKey) < 32)
    {
        throw new InvalidOperationException("Jwt.SecurityKey invalida para producao. Use uma chave real com 32+ bytes.");
    }

    if (string.IsNullOrWhiteSpace(adminOptions.ApiKey) ||
        string.Equals(adminOptions.ApiKey, "trocar-esta-chave", StringComparison.OrdinalIgnoreCase) ||
        adminOptions.ApiKey.Length < 24)
    {
        throw new InvalidOperationException("Admin.ApiKey invalida para producao. Defina uma chave forte com 24+ caracteres.");
    }
}
