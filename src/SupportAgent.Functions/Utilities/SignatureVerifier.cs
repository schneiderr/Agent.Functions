
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace SupportAgent.Functions.Utilities;

public class SignatureVerifier
{
    private readonly ILogger<SignatureVerifier> _log;
    public SignatureVerifier(ILogger<SignatureVerifier> log) => _log = log;

    public bool IsValid(IDictionary<string, string> headers, string body, string secret)
    {
        // Simple dev stub: accept if header equals secret
        if (headers.TryGetValue("x-signature", out var sig) && sig == secret) return true;

        // Example HMAC (use per your helpdesk vendor)
        // var key = Encoding.UTF8.GetBytes(secret);
        // using var hmac = new HMACSHA256(key);
        // var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
        // var expected = Convert.ToHexString(hash).ToLowerInvariant();
        // return headers.TryGetValue("x-signature", out var provided) && provided == expected;

        _log.LogWarning("Signature invalid");
        return false;
    }
}
