
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SupportAgent.Functions.Models;

namespace SupportAgent.Functions.Functions;

public class Orchestrator
{
    [Function("TicketOrchestrator")]
    public static async Task Run([OrchestrationTrigger] TaskOrchestrationContext ctx)
    {
        var evt = ctx.GetInput<SupportRequestEvent>()!;

        // Idempotency
        var already = await ctx.CallActivityAsync<bool>("CheckIdempotency", evt.IdempotencyKey());
        if (already) return;

        // Evaluate rule to select playbook & policy
        var plan = await ctx.CallActivityAsync<(string playbook,string policy,Dictionary<string,string> mergedInputs)>("EvaluateRules", evt);

        // Policy check
        var ok = await ctx.CallActivityAsync<bool>("EvaluatePolicy", (evt, plan.policy, plan.mergedInputs));
        if (!ok)
        {
            await ctx.CallActivityAsync("Notify", ($"Policy blocked for {evt.RequestId}", "tickets"));
            return;
        }

        // Execute playbook (sub-orchestrator optional; simple activity here)
        ExecResult result = await ctx.CallActivityAsync<ExecResult>($"Playbook_{plan.playbook}", (evt, plan.mergedInputs));

        // Audit & notify
        await ctx.CallActivityAsync("WriteAudit", (evt, result));
        var status = result.Success ? "done" : "failed";
        await ctx.CallActivityAsync("Notify", ($"{evt.RequestId} {status}: {result.Message}", "tickets"));

        // Mark idempotent after success
        if (result.Success)
            await ctx.CallActivityAsync("MarkIdempotent", evt.IdempotencyKey());
    }
}
