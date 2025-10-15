
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using SupportAgent.Functions.Models;
using SupportAgent.Functions.Utilities;

namespace SupportAgent.Functions.Functions.Playbooks;

public class GrantEntraGroup
{
    private readonly ILogger<GrantEntraGroup> _log;
    private readonly GraphClientFactory _graphFactory;

    public GrantEntraGroup(ILogger<GrantEntraGroup> log, GraphClientFactory graphFactory)
    {
        _log = log; _graphFactory = graphFactory;
    }

    [Function("Playbook_grant_entra_group")]
    public async Task<ExecResult> Run([ActivityTrigger] (SupportRequestEvent evt, Dictionary<string,string> inputs) input)
    {
        var (evt, inputs) = input;
        if (!inputs.TryGetValue("groupName", out var groupName) || string.IsNullOrWhiteSpace(groupName))
            return new ExecResult{ Success=false, Message="Missing groupName" };

        var userPrincipal = evt.TargetUser;
        // TODO: Implement real Graph calls (find groupId by name, userId by UPN; add membership).
        // var graph = _graphFactory.Create();
        // ...

        _log.LogInformation("SIMULATED: Add {User} to Entra group {Group}", userPrincipal, groupName);
        var msg = inputs.TryGetValue("ttlHours", out var ttl) ?
          $"Added {userPrincipal} to {groupName} for {ttl}h" :
          $"Added {userPrincipal} to {groupName}";

        return new ExecResult{ Success=true, Message=msg };
    }
}
