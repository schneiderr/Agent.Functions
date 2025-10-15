
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using SupportAgent.Functions.Utilities;

var host = new HostBuilder()
    //.ConfigureFunctionsWorkerDefaults(builder =>
    //{
    //    builder.AddApplicationInsights();
    //})
    .ConfigureAppConfiguration((ctx, config) =>
    {
        config.AddJsonFile("Policy/policy.json", optional: true, reloadOnChange: true);
        config.AddJsonFile("Policy/rules.json", optional: true, reloadOnChange: true);
    })
    .ConfigureServices(services =>
    {
        services.AddSingleton<IdempotencyStore>();
        services.AddSingleton<SignatureVerifier>();
        services.AddSingleton<NotificationClient>();
        services.AddSingleton<GraphClientFactory>();
    })
    .Build();

host.Run();
