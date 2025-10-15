
namespace SupportAgent.Functions.Models;

public record ExecResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public Dictionary<string,string> Data { get; init; } = new();
}
