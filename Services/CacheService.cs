using Microsoft.Extensions.Caching.Memory;

namespace SitePecasEletricas.Services;

/// <summary>
/// Servico de cache para melhorar performance de buscas repetidas.
/// </summary>
public sealed class CacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<CacheService> _logger;
    private readonly HashSet<string> _cacheKeys = new();

    public CacheService(IMemoryCache memoryCache, ILogger<CacheService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
    }

    public async Task<T?> GetOrComputeAsync<T>(string key, Func<Task<T>> factory, TimeSpan? duration = null)
    {
        if (_memoryCache.TryGetValue(key, out T? cachedValue))
        {
            _logger.LogDebug("Cache hit: {Key}", key);
            return cachedValue;
        }

        _logger.LogDebug("Cache miss: {Key}", key);
        var value = await factory();

        var cacheOptions = new MemoryCacheEntryOptions();
        if (duration.HasValue)
        {
            cacheOptions.SetAbsoluteExpiration(duration.Value);
        }
        else
        {
            // Default: 1 hora
            cacheOptions.SetAbsoluteExpiration(TimeSpan.FromHours(1));
        }

        _memoryCache.Set(key, value, cacheOptions);
        _cacheKeys.Add(key);

        return value;
    }

    public void Remove(string key)
    {
        _memoryCache.Remove(key);
        _cacheKeys.Remove(key);
        _logger.LogDebug("Removed from cache: {Key}", key);
    }

    public void RemoveByPrefix(string prefix)
    {
        var keysToRemove = _cacheKeys.Where(x => x.StartsWith(prefix)).ToList();
        foreach (var key in keysToRemove)
        {
            Remove(key);
        }
        _logger.LogInformation("Removed {Count} cache entries with prefix: {Prefix}", keysToRemove.Count, prefix);
    }

    public void Clear()
    {
        foreach (var key in _cacheKeys.ToList())
        {
            _memoryCache.Remove(key);
        }
        _cacheKeys.Clear();
        _logger.LogInformation("Cache cleared entirely");
    }
}
