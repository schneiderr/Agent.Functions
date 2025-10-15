
using Microsoft.Extensions.Logging;

namespace SupportAgent.Functions.Utilities;

public class IdempotencyStore
{
    private readonly ILogger<IdempotencyStore> _log;
    private static readonly HashSet<string> _keys = new(); // swap with durable-entity or table storage in prod
    public IdempotencyStore(ILogger<IdempotencyStore> log) => _log = log;

    public bool Exists(string key) => _keys.Contains(key);
    public void Add(string key)
    {
        if (_keys.Add(key)) _log.LogInformation("Idempotency key saved: {Key}", key);
    }
}
