
using Azure.Identity;
using Microsoft.Graph;

namespace SupportAgent.Functions.Utilities;

public class GraphClientFactory
{
    // Wire to use ManagedIdentityCredential in Azure, or ClientSecretCredential locally if needed
    public GraphServiceClient Create()
    {
        var scopes = new[] { "https://graph.microsoft.com/.default" };
        var credential = new DefaultAzureCredential();
        return new GraphServiceClient(credential, scopes);
    }
}
