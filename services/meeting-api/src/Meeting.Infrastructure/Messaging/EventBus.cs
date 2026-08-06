using System.Collections.Concurrent;
using System.Text.Json;
using Confluent.Kafka;
using Meeting.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Meeting.Infrastructure.Messaging;

public sealed class InMemoryEventBus(ILogger<InMemoryEventBus> log) : IEventBus
{
    private readonly ConcurrentDictionary<string, ConcurrentQueue<string>> _topics = new();

    public Task PublishAsync<T>(string topic, T payload, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(payload);
        var q = _topics.GetOrAdd(topic, _ => new ConcurrentQueue<string>());
        q.Enqueue(json);
        log.LogDebug("Event {Topic}: {Payload}", topic, json);
        return Task.CompletedTask;
    }

    public IReadOnlyList<string> Drain(string topic)
    {
        if (!_topics.TryGetValue(topic, out var q)) return [];
        var list = new List<string>();
        while (q.TryDequeue(out var item)) list.Add(item);
        return list;
    }
}

public sealed class KafkaEventBus(ILogger<KafkaEventBus> log) : IEventBus, IDisposable
{
    private readonly IProducer<string, string>? _producer = CreateProducer(log);

    private static IProducer<string, string>? CreateProducer(ILogger log)
    {
        var bootstrap = Environment.GetEnvironmentVariable("KAFKA_BOOTSTRAP_SERVERS");
        if (string.IsNullOrWhiteSpace(bootstrap)) return null;
        try
        {
            return new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = bootstrap,
                Acks = Acks.Leader
            }).Build();
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Kafka producer unavailable");
            return null;
        }
    }

    public async Task PublishAsync<T>(string topic, T payload, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(payload);
        if (_producer is null)
        {
            log.LogDebug("Kafka disabled — drop {Topic}", topic);
            return;
        }

        try
        {
            await _producer.ProduceAsync(topic, new Message<string, string>
            {
                Key = Guid.NewGuid().ToString("N"),
                Value = json
            }, ct);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Kafka publish failed for {Topic}", topic);
        }
    }

    public void Dispose() => _producer?.Dispose();
}

public sealed class CompositeEventBus(InMemoryEventBus memory, KafkaEventBus kafka) : IEventBus
{
    public async Task PublishAsync<T>(string topic, T payload, CancellationToken ct = default)
    {
        await memory.PublishAsync(topic, payload, ct);
        await kafka.PublishAsync(topic, payload, ct);
    }
}
