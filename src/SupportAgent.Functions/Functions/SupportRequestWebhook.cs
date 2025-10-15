using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SupportAgent.Functions.Models;
using SupportAgent.Functions.Utilities;
using System.Net;
using System.Text.Json;

namespace SupportAgent.Functions.Functions;

public class SupportRequestWebhook
{
    private readonly ILogger<SupportRequestWebhook> _log;
    private readonly SignatureVerifier _verifier;
    private readonly IConfiguration _config;

    public SupportRequestWebhook(ILogger<SupportRequestWebhook> log, SignatureVerifier verifier, IConfiguration config)
    {
        _log = log; _verifier = verifier; _config = config;
    }

    [Function("TicketWebhook")]
    public async Task<SupportRequestWebhookOutputs> Run(
      [HttpTrigger(AuthorizationLevel.Function, "post", Route = "support/request/webhook")] HttpRequestData req)
    {
        var res = req.CreateResponse(); // default 200 unless changed
        var body = await new StreamReader(req.Body).ReadToEndAsync();

        var signature = req.Headers.TryGetValues("x-signature", out var vals)
            ? vals.FirstOrDefault() ?? string.Empty
            : string.Empty;

        var secret = _config["WebhookSecret"] ?? string.Empty;

        if (!_verifier.IsValid(new Dictionary<string, string> { { "x-signature", signature } }, body, secret))
        {
            res.StatusCode = HttpStatusCode.Unauthorized;
            await res.WriteStringAsync("Invalid signature");
            return new SupportRequestWebhookOutputs { HttpResponse = res }; // no queue message
        }

        SupportRequestEvent? evt;
        try
        {
            evt = JsonSerializer.Deserialize<SupportRequestEvent>(body,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Bad payload");
            evt = null;
        }

        if (evt is null || string.IsNullOrWhiteSpace(evt.Status))
        {
            res.StatusCode = HttpStatusCode.BadRequest;
            await res.WriteStringAsync("Invalid payload");
            return new SupportRequestWebhookOutputs { HttpResponse = res };
        }

        // Minimal status gating (broaden via rules.json in the orchestrator)
        if (!string.Equals(evt.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            await res.WriteStringAsync("Ignored: status not actionable.");
            return new SupportRequestWebhookOutputs { HttpResponse = res };
        }

        // ✅ In isolated, set the queue output by returning it on the POCO
        var message = JsonSerializer.Serialize(evt);
        await res.WriteStringAsync("Queued");
        return new SupportRequestWebhookOutputs
        {
            QueueMessage = message,
            HttpResponse = res
        };
    }
}

public class SupportRequestWebhookOutputs
{
    [QueueOutput("%QueueName%")]
    public string? QueueMessage { get; set; }

    // The runtime uses this as the HTTP response
    public HttpResponseData? HttpResponse { get; set; }
}
