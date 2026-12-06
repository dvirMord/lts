using lts.Configuration;
using lts.Interfaces;
using lts.Services;
using lts.Services.GeoServerService;
using static lts.Constants.Constants;
using static lts.Constants.Constants.SwaggerConfig;
using static lts.Constants.Constants.Logging;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(SwaggerConfig.Version, new()
    {
        Title = SwaggerConfig.Title,
        Version = SwaggerConfig.Version,
        Description = SwaggerConfig.Description
    });
});

builder.Services.AddSingleton<IKafkaConsumerFactory, KafkaConsumerFactory>();
builder.Services.AddSingleton<ITelemetryStreamService, TelemetryStreamService>();
builder.Services.AddSingleton<IGeoServerClient, GeoServerClient>();
builder.Services.AddSingleton<ISubscriberRegistry, SubscriberRegistry>();
builder.Services.AddScoped<ITelemetryLookupService, TelemetryLookupService>();
builder.Services.AddHostedService<GeoServerListenerHostedService>();
builder.Services.AddHttpClient<IUavManagerClient, UavManagerClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration[UavManagerApi.BaseUrlKey]!));

// Kafka Configuration
builder.Services.Configure<KafkaConsumerConfig>(
    builder.Configuration.GetSection(KafkaConsumerConfig.SectionName));


// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();
var logger = app.Services.GetRequiredService<ILogger<Program>>();

logger.LogInformation(ApplicationStarting);
logger.LogInformation(app.Environment.IsDevelopment() ? EnvironmentDev : EnvironmentProd);

// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(SwaggerConfig.Endpoint, $"{SwaggerConfig.Title} {SwaggerConfig.Version}");
        options.RoutePrefix = SwaggerConfig.RoutePrefix;
    });

    logger.LogInformation(SwaggerUrl, TelemetryStreamAdditionalMessages.SwaggerUrlLocalhost);
}

app.MapControllers();

logger.LogInformation(ApplicationStarted);

app.Run();