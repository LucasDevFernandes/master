namespace SitePecasEletricas.Options;

/// <summary>
/// Configuracoes para JWT (JSON Web Tokens).
/// Substitui a validacão simples de header por autenticaction robusta.
/// </summary>
public sealed class JwtOptions
{
    public static string SectionName => "Jwt";

    // Chave secreta para assinar tokens (deve ser forte e longa, com 256+ bits)
    public string SecurityKey { get; set; } = string.Empty;

    // Emissor do token (nome da aplicacao)
    public string Issuer { get; set; } = "SitePecasEletricas";

    // Audiência do token (quem pode usar)
    public string Audience { get; set; } = "SitePecasEletricasUsers";

    // Tempo de expiracao do token em minutos
    public int ExpirationMinutes { get; set; } = 1440; // 24 horas
}
