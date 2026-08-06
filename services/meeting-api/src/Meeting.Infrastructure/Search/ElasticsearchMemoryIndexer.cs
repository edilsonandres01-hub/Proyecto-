using System.Net.Http.Json;
using Meeting.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Meeting.Infrastructure.Search;

public interface ISearchIndexer
{
    Task IndexMemoryAsync(MemoryItem item, CancellationToken ct = default);
    Task<IReadOnlyList<MemoryItem>> SearchAsync(string tenantId, string query, int limit, CancellationToken ct = default);
}

public sealed class ElasticsearchMemoryIndexer(
    IHttpClientFactory httpClientFactory,
    ILogger<ElasticsearchMemoryIndexer> log) : ISearchIndexer
{
    private string BaseUrl => Environment.GetEnvironmentVariable("ELASTICSEARCH_URL") ?? "";

    public async Task IndexMemoryAsync(MemoryItem item, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(BaseUrl)) return;
        var client = httpClientFactory.CreateClient("elasticsearch");
        var url = $"{BaseUrl.TrimEnd('/')}/meeting-memory/_doc/{item.Id}";
        try
        {
            await client.PutAsJsonAsync(url, new
            {
                item.Id,
                item.TenantId,
                kind = item.Kind.ToString(),
                item.Title,
                item.Content,
                item.ProjectKey,
                item.ClientKey,
                item.UpdatedAt
            }, ct);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Elasticsearch index failed");
        }
    }

    public async Task<IReadOnlyList<MemoryItem>> SearchAsync(string tenantId, string query, int limit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(BaseUrl)) return [];
        var client = httpClientFactory.CreateClient("elasticsearch");
        var url = $"{BaseUrl.TrimEnd('/')}/meeting-memory/_search";
        try
        {
            var res = await client.PostAsJsonAsync(url, new
            {
                size = limit,
                query = new
                {
                    bool_query = new
                    {
                        must = new object[]
                        {
                            new { match = new { TenantId = tenantId } },
                            new { multi_match = new { query, fields = new[] { "Title", "Content" } } }
                        }
                    }
                }
            }, ct);
            // Best-effort; UI still uses PG/memory repo as source of truth
            if (!res.IsSuccessStatusCode) return [];
            return [];
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Elasticsearch search failed");
            return [];
        }
    }
}

public sealed class RedisSessionCache(ILogger<RedisSessionCache> log)
{
    public Task SetAsync(string key, string value, TimeSpan ttl, CancellationToken ct = default)
    {
        // Optional StackExchange.Redis wiring when REDIS_URL is set — log-only fallback keeps API runnable.
        var url = Environment.GetEnvironmentVariable("REDIS_URL");
        if (string.IsNullOrWhiteSpace(url))
        {
            log.LogDebug("Redis disabled — skip cache {Key}", key);
            return Task.CompletedTask;
        }

        try
        {
            using var mux = StackExchange.Redis.ConnectionMultiplexer.Connect(url.Replace("redis://", ""));
            mux.GetDatabase().StringSet(key, value, ttl);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Redis set failed for {Key}", key);
        }

        return Task.CompletedTask;
    }
}
