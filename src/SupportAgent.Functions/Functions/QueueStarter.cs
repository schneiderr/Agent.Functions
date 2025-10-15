using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.DurableTask.Client;
using SupportAgent.Functions.Models;

namespace SupportAgent.Functions.Functions;

public class QueueStarter
{
    private readonly ILogger<QueueStarter> _log;
    public QueueStarter(ILogger<QueueStarter> log) => _log = log;

    [Function("QueueStarter")]
    public async Task Run([QueueTrigger("%QueueName%")] string raw,
        [DurableClient] DurableTaskClient client)
    {
        var evt = JsonSerializer.Deserialize<SupportRequestEvent>(raw)!;
        var instanceId = evt.RequestId ?? Guid.NewGuid().ToString("N");
        await client.ScheduleNewOrchestrationInstanceAsync("TicketOrchestrator", evt);
        _log.LogInformation("Orchestration started: {InstanceId}", instanceId);
    }
}
