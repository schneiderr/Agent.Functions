
# Support-Agent Starter (Azure Functions + Durable + Policy + Playbooks)

An event-driven starter repo for automating support-ticket actions. 
When a ticket reaches a target status (e.g., **Approved**), a Durable Functions workflow executes a **playbook** (e.g., granting Entra ID group access) behind **policy** guardrails.

## Highlights
- **Azure Functions .NET 8 (Isolated)** + **Durable Functions** orchestrations
- **Webhook → Queue → Orchestrator → Playbook** pattern
- **Policy-driven** decisions (`Policy/policy.json`) and **rules mapping** (`Policy/rules.json`)
- **Idempotency**, **auditing**, and **notification** stubs
- Example **Entra ID group add** playbook via Microsoft Graph (stubbed; wire your auth)
- Production-minded structure, DI, and logging

---

## Quick Start

### Prereqs
- .NET 8 SDK
- Azure Functions Core Tools v4
- Azure Storage Emulator (Azurite) or a real Storage account
- (Optional) App Insights resource

### Setup
```bash
# restore & build
dotnet restore
dotnet build -c Debug

# run (from repo root)
func start --prefix src/SupportAgent.Functions
```
> Alternatively: `cd src/SupportAgent.Functions && func start`

### Local Settings
Copy and adjust:
```bash
cp src/SupportAgent.Functions/local.settings.Sample.json src/SupportAgent.Functions/local.settings.json
```

### Test the webhook
```bash
curl -X POST http://localhost:7071/api/tickets/webhook   -H "x-signature: dev"   -H "Content-Type: application/json"   -d @sample-ticket.json
```

### Sample payload
```json
{
  "ticketId": "IT-1234",
  "system": "Jira",
  "status": "Approved",
  "requester": "sam@contoso.com",
  "approver": "mgr@contoso.com",
  "targetUser": "alice@contoso.com",
  "action": "grant",
  "resource": "EntraGroup",
  "inputs": { "groupName": "SQL-Prod-DataReaders", "ttlHours": "24", "justification": "Support on incident INC-555" },
  "labels": ["access", "prod"],
  "environment": "prod",
  "ticketLink": "https://jira/IT-1234"
}
```

---

## Project Layout

```
src/SupportAgent.Functions
├─ Program.cs                     # DI & worker host
├─ SupportAgent.Functions.csproj  # .NET 8 isolated worker + Durable
├─ host.json
├─ local.settings.Sample.json
├─ Models/
│  ├─ TicketEvent.cs
│  ├─ ExecResult.cs
├─ Policy/
│  ├─ policy.json                 # guardrails
│  └─ rules.json                  # status-to-playbook mapping
├─ Utilities/
│  ├─ SignatureVerifier.cs
│  ├─ IdempotencyStore.cs
│  ├─ GraphClientFactory.cs       # stub
│  └─ NotificationClient.cs       # stub
├─ Functions/
│  ├─ TicketWebhook.cs            # HTTP webhook -> queue
│  ├─ QueueStarter.cs             # queue -> start orchestration
│  ├─ Orchestrator.cs             # durable orchestrator
│  ├─ Activities.cs               # activities (policy, audit, notify)
│  └─ Playbooks/
│     └─ GrantEntraGroup.cs       # example playbook (Graph)
```

---

## Configure Policies & Rules

- `Policy/policy.json`: declarative guardrails (required fields, allowed groups, TTL limits).
- `Policy/rules.json`: maps inbound events to a specific playbook and policy.

Update these to match your systems and conventions.

---

## Deployment Notes

- Set **managed identity** or client credentials for Microsoft Graph, Azure RBAC, etc.
- Store secrets in **Azure Key Vault** (never in code).
- Wire **App Insights** connection string for tracing/orchestration.
- Configure **queue names**, **storage connection**, **webhook secret**, etc. in `local.settings.json` and App Settings in Azure.

---

## License
MIT
