using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TrackHub.Function.Aggregation.Aggregators;
using TrackHub.Persistence.CosmosDb;
using TrackHub.Persistence.Sql;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddSqlDataServices(builder.Configuration.GetConnectionString("TrackHubDb")
    ?? throw new InvalidOperationException("Missing connection string 'TrackHubDb'."));

builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights()
    .Configure<CosmosClientOptions>(builder.Configuration.GetSection("CosmosDb"))
    .AddScoped<IExerciseAggregator, ExerciseAggregator>()
    .AddScoped<ISongAggregator, SongAggregator>()
    .AddDataServices();

builder.Build().Run();
