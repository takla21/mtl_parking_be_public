using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MTLParking.Backend.Business;
using MTLParking.Backend.Functions;
using MTLParking.Backend.Database;
using Polly;
using Polly.Retry;
using Polly.Telemetry;
using RequestsSignature.Core;
using RequestsSignature.MtlParking;
using MTLParking.Backend.ExternalApis;
using MtlParking.Backend.Functions;
using Microsoft.Extensions.Logging;
using Serilog;

var builder = FunctionsApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.json");
#else
builder.Configuration.AddAzureAppConfiguration(Environment.GetEnvironmentVariable("ConfigurationConnectionString"));
#endif

builder.Services.Configure<JsonSerializerOptions>(options =>
{
    options.AllowTrailingCommas = true;
    options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
    options.PropertyNameCaseInsensitive = true;
});

builder.Services.RegisterRefitRepositories(builder.Configuration);

#if DEBUG
builder.Services.AddSingleton(s => new CosmosClient(
    connectionString: Environment.GetEnvironmentVariable("DatabaseConnectionString"),
    clientOptions: new CosmosClientOptions()
    {
        AllowBulkExecution = true,
        ConnectionMode = ConnectionMode.Gateway,
    }
));
#else
builder.Services.AddSingleton(s => new CosmosClient(
    "{Path to database}",
    new DefaultAzureCredential(),
    clientOptions: new CosmosClientOptions()
    {
        AllowBulkExecution = true,
        ConnectionMode = ConnectionMode.Gateway,
    }
));
#endif

builder.Services.AddSingleton<IAzureFactory>(s =>
{
#if DEBUG
    var connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
#else
    var connectionString = string.Empty;
#endif

    var config = new AzureFactoryConfiguration()
    {
        ConnectionString = connectionString,
        StorageName = "mtlparkingstorage",
        UseConnectionString = !string.IsNullOrEmpty(connectionString)
    };
    return new AzureFactory(config);
});

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

builder.Services.AddResiliencePipeline("CosmosDBTooManyRequestBulkAdd", b =>
{
    var configuration = builder.Configuration.GetSection("Resilience").Get<ResilienceConfiguration>() ?? new ResilienceConfiguration();

    b.AddRetry(new RetryStrategyOptions
    {
        ShouldHandle = new PredicateBuilder().Handle<CosmosException>(ex => ex.StatusCode == HttpStatusCode.TooManyRequests),
        BackoffType = DelayBackoffType.Linear,
        MaxRetryAttempts = configuration.MaxRetryAttempts,
        Delay = configuration.Delay,
        UseJitter = true,
    });

    b.AddTimeout(configuration.Timeout);

    // Configuring telemetry to avoid pollution the logs due to prolly logs.
    var telemetryOptions = new TelemetryOptions();
    telemetryOptions.SeverityProvider = args => args.Event.EventName switch
    {
        "OnRetry" => ResilienceEventSeverity.Error,
        "ExecutionAttempt" => ResilienceEventSeverity.Error,
        _ => args.Event.Severity
    };
    b.ConfigureTelemetry(telemetryOptions);
});

builder.Services.AddAzureAppConfiguration();

#if DEBUG
builder.Logging.ClearProviders();
builder.Services.AddLogging(lb => lb.AddSerilog(new LoggerConfiguration()
            .WriteTo.File("logs/myapp.txt", rollingInterval: RollingInterval.Day)
            .CreateLogger()));
#endif

builder.Services.Configure<RequestsSignatureOptions>(builder.Configuration.GetSection(nameof(RequestsSignatureOptions)));

builder.Services.AddSingleton<IRequestsSignatureValidationService, RequestsSignatureValidationService>();
builder.Services.AddSingleton<INonceRepository, MemoryCacheNonceRepository>();
builder.Services.AddSingleton<ISignatureBodySigner, HashAlgorithmSignatureBodySigner>();
builder.Services.AddSingleton<ISignatureBodySourceBuilder, SignatureBodySourceBuilder>();

builder.Services.AddSingleton<IParkingSignAssetService, ParkingSignAssetService>();

builder.Services.RegisterDatabaseRepositories();

builder.Services.AddSingleton<IStreetService, StreetService>();
builder.Services.AddSingleton<IStreetService, StreetService>();
builder.Services.AddSingleton<IParkingService, ParkingService>();
builder.Services.AddSingleton<IStreetSegmentationService, StreetSegmentationService>();
builder.Services.AddSingleton<IParkingSpotFactory, ParkingSpotFactory>();
builder.Services.AddSingleton<IRuleFactory, RuleFactory>();
builder.Services.AddSingleton<IDistrictParkingPostBoundsService, DistrictParkingPostBoundsService>();
builder.Services.AddSingleton<IStreetMergerService, StreetMergerService>();
builder.Services.AddSingleton<IDistrictService, DistrictService>();
builder.Services.AddSingleton<IVersionCheckService, MobileVersionCheckService>();
builder.Services.AddSingleton<ISpotBoundsDistributionService, SpotBoundsDistributionService>();
builder.Services.AddSingleton<IVersionService, AzureVersionService>();

builder.ConfigureFunctionsWebApplication();

builder.Build().Run();
