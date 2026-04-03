namespace SitePecasEletricas.Services;

/// <summary>
/// Interface para geracao e validacao de JWT tokens.
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// Gera um token JWT para um usuario/admin.
    /// </summary>
    string GenerateToken(string userId, string role = "viewer");

    /// <summary>
    /// Valida se um token eh valido.
    /// </summary>
    bool ValidateToken(string token, out string? userId, out string? role);
}
