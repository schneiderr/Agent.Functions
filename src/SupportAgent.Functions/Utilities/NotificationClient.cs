
using Microsoft.Extensions.Logging;

namespace SupportAgent.Functions.Utilities;

public class NotificationClient
{
    private readonly ILogger<NotificationClient> _log;
    public NotificationClient(ILogger<NotificationClient> log) => _log = log;

    public Task SendAsync(string channel, string message)
    {
        // TODO: Implement Teams/Slack/webhook post. For now we log.
        _log.LogInformation("[Notify:{Channel}] {Message}", channel, message);
        return Task.CompletedTask;
    }
}
