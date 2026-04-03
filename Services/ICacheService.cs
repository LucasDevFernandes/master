namespace SitePecasEletricas.Services;

/// <summary>
/// Interface para servico de cache em memoria.
/// Acelera buscas repetidas e reduz carga no banco.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Obtem do cache ou computa valor se nao existe.
    /// </summary>
    Task<T?> GetOrComputeAsync<T>(string key, Func<Task<T>> factory, TimeSpan? duration = null);

    /// <summary>
    /// Remove uma entrada do cache.
    /// </summary>
    void Remove(string key);

    /// <summary>
    /// Remove todas as entradas que começam com um prefixo.
    /// </summary>
    void RemoveByPrefix(string prefix);

    /// <summary>
    /// Limpa tudo o cache.
    /// </summary>
    void Clear();
}
