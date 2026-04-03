namespace SitePecasEletricas.Options;

/// <summary>
/// Configuracoes de seguranca simples para endpoints administrativos.
/// </summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    // Chave compartilhada para operacoes administrativas.
    public string ApiKey { get; set; } = "trocar-esta-chave";

    // Nome do header HTTP usado para enviar a chave.
    public string ApiKeyHeaderName { get; set; } = "X-Admin-Key";
}
