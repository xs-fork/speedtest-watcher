using System.Collections.Concurrent;
using SpeedtestWatcher.Application.Models.Events;

namespace SpeedtestWatcher.Application.Services;

internal sealed class DeferredIntegrationQueue
{
    private const int MaxPendingPerIntegration = 10;

    private readonly ConcurrentDictionary<string, ConcurrentQueue<IntegrationEvent>> _pending = new(StringComparer.Ordinal);

    public void Enqueue(string integrationId, IntegrationEvent integrationEvent)
    {
        var queue = _pending.GetOrAdd(integrationId, _ => new ConcurrentQueue<IntegrationEvent>());
        while (queue.Count >= MaxPendingPerIntegration)
        {
            queue.TryDequeue(out _);
        }

        queue.Enqueue(integrationEvent);
    }

    public List<IntegrationEvent> Drain(string integrationId)
    {
        if (!_pending.TryRemove(integrationId, out var queue)) return [];

        List<IntegrationEvent> items = [];
        while (queue.TryDequeue(out var item))
        {
            items.Add(item);
        }

        return items;
    }
}
