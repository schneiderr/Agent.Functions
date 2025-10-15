
namespace SupportAgent.Functions.Models;

public record SupportRequestEvent
{
    public string RequestId { get; init; } = default!;
    public string System { get; init; } = default!;
    public string Status { get; init; } = default!;
    public string Requester { get; init; } = default!;
    public string Approver { get; init; } = default!;
    public string TargetUser { get; init; } = default!;
    public string Action { get; init; } = default!;
    public string Resource { get; init; } = default!;
    public Dictionary<string,string> Inputs { get; init; } = new();
    public string[] Labels { get; init; } = Array.Empty<string>();
    public string Environment { get; init; } = "dev";
    public string TicketLink { get; init; } = string.Empty;
    // computed idempotency key helper
    public string IdempotencyKey() => $"{RequestId}:{Action}:{TargetUser}:{Resource}";
}
