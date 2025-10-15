
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SupportAgent.Functions.Models;
using SupportAgent.Functions.Utilities;

namespace SupportAgent.Functions.Functions;

public class Activities
{
    private readonly ILogger<Activities> _log;
    private readonly IConfiguration _config;
    private readonly IdempotencyStore _idem;
    private readonly NotificationClient _notify;

    public Activities(ILogger<Activities> log, IConfiguration config, IdempotencyStore idem, NotificationClient notify)
    {
        _log = log; _config = config; _idem = idem; _notify = notify;
    }

    [Function("CheckIdempotency")]
    public bool CheckIdempotency([ActivityTrigger] string key) => _idem.Exists(key);

    [Function("MarkIdempotent")]
    public void MarkIdempotent([ActivityTrigger] string key) => _idem.Add(key);

    [Function("EvaluateRules")]
    public (string playbook,string policy,Dictionary<string,string> mergedInputs) EvaluateRules([ActivityTrigger] SupportRequestEvent evt)
    {
        // Very simple matching over rules.json
        var rulesSection = _config.GetSection("rules");
        foreach (var child in rulesSection.GetChildren())
        {
            var when = child.GetSection("when");
            var system = when["system"];
            var status = when["status"];
            var labelContains = when["labels.contains"];

            bool match = true;
            if (!string.IsNullOrEmpty(system) && !string.Equals(system, evt.System, StringComparison.OrdinalIgnoreCase)) match = false;
            if (!string.IsNullOrEmpty(status) && !string.Equals(status, evt.Status, StringComparison.OrdinalIgnoreCase)) match = false;
            if (!string.IsNullOrEmpty(labelContains) && (evt.Labels?.Contains(labelContains) != true)) match = false;

            if (match)
            {
                var playbook = child["playbook"] ?? "noop";
                var policy = child["policy"] ?? "access_standard";
                var inputs = child.GetSection("inputs").GetChildren().ToDictionary(c => c.Key, c => c.Value ?? "");
                // Merge rule inputs with event inputs (event overrides by default)
                var merged = new Dictionary<string,string>(inputs);
                foreach (var kv in evt.Inputs) merged[kv.Key] = kv.Value;
                return (playbook, policy, merged);
            }
        }

        // default no-op
        return ("noop", "access_standard", evt.Inputs);
    }

    public record EvaluatePolicyInput(
    SupportRequestEvent evt,
    string policyName,
    Dictionary<string, string> mergedInputs);

    [Function("EvaluatePolicy")]
    public bool EvaluatePolicy(
    [ActivityTrigger] EvaluatePolicyInput input,
    FunctionContext ctx)
    {
        var (evt, policyName, mergedInputs) = input;

        var policy = _config.GetSection(policyName);
        if (!policy.Exists())
        {
            _log.LogWarning("Policy not found: {Policy}", policyName);
            return false;
        }

        var requires = policy.GetSection("requires").Get<string[]>() ?? Array.Empty<string>();
        foreach (var req in requires)
        {
            bool ok = req switch
            {
                "approver" => !string.IsNullOrWhiteSpace(evt.Approver),
                "ticketLink" => !string.IsNullOrWhiteSpace(evt.TicketLink),
                "inputs.justification" => mergedInputs.TryGetValue("justification", out var j) && !string.IsNullOrWhiteSpace(j),
                _ => true
            };
            if (!ok) { _log.LogWarning("Policy missing requirement: {Req}", req); return false; }
        }

        foreach (var deny in policy.GetSection("denyIf").GetChildren())
        {
            var field = deny["field"];
            var equalsVal = deny["equals"];
            var unless = deny["unless"];

            bool cond = field switch
            {
                "environment" => string.Equals(evt.Environment, equalsVal, StringComparison.OrdinalIgnoreCase),
                _ => false
            };

            bool unlessOk = false;
            if (!string.IsNullOrEmpty(unless) && unless.StartsWith("labels.contains:"))
            {
                var label = unless.Split(':', 2)[1];
                unlessOk = evt.Labels?.Contains(label) == true;
            }

            if (cond && !unlessOk)
            {
                _log.LogWarning("Policy denyIf matched: {Field}=={Value}", field, equalsVal);
                return false;
            }
        }

        if (int.TryParse(policy["maxTtlHours"], out var max) &&
            mergedInputs.TryGetValue("ttlHours", out var ttlRaw) &&
            int.TryParse(ttlRaw, out var ttl) &&
            ttl > max)
        {
            _log.LogWarning("TTL {Ttl} exceeds max {Max}", ttl, max);
            return false;
        }

        return true;
    }

    public record AuditInput(
        SupportRequestEvent evt,
        ExecResult execResult);

    [Function("WriteAudit")]
    public Task WriteAudit([ActivityTrigger] AuditInput input, FunctionContext ctx)
    {
       var evt = input.evt;
        var record = new {
            evt.RequestId, evt.Requester, evt.Approver, evt.TargetUser, evt.Action, evt.Resource, evt.Environment,
            Inputs = evt.Inputs, Result = input.execResult, TimestampUtc = DateTime.UtcNow
        };
        // TODO: Persist to Table Storage or Log Analytics. For now, log.
        _log.LogInformation("AUDIT: {Json}", JsonSerializer.Serialize(record));
        return Task.CompletedTask;
    }

    [Function("Notify")]
    public Task Notify([ActivityTrigger] (string message, string channel) input)
        => _notify.SendAsync(input.channel, input.message);
}
