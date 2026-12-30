using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using TrackHub.Function.Aggregation.Aggregators;
using TrackHub.Messaging.Aggregations;

namespace TrackHub.Function.Aggregation;

public class AggregationFunction
{
    private readonly ILogger<AggregationFunction> _logger;
    private readonly IExerciseAggregator _exerciseAggregator;
    private readonly ISongAggregator _songAggregator;

    public AggregationFunction(ILogger<AggregationFunction> logger, IExerciseAggregator exerciseAggregator, ISongAggregator songAggregator)
    {
        _logger = logger;
        _exerciseAggregator = exerciseAggregator;
        _songAggregator = songAggregator;
    }

    [Function("aggregation")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest request, CancellationToken cancellationToken)
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["AggregationRequestId"] = request.Headers["X-Aggregation-Id"].FirstOrDefault() ?? request.HttpContext.TraceIdentifier
        });

        AggregationEventMessage? payload;

        try
        {
            payload = await JsonSerializer.DeserializeAsync<AggregationEventMessage>(
                request.Body,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }, cancellationToken);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON payload");
            return new BadRequestObjectResult("Invalid JSON payload");
        }

        if (payload is null)
            return new BadRequestObjectResult("Payload is required");

        var stage = "exercise aggregation";
        try
        {
            await _exerciseAggregator.AggregateExercise(payload, cancellationToken);
            stage = "song aggregation and SQL ranking";
            await _songAggregator.AggregateSong(payload, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed during {Stage} for user {UserId} on {PlayDate}",
                stage, payload.UserId, payload.PlayDate);
            throw;
        }

        _logger.LogInformation("Processed aggregation event for user {UserId}", payload.UserId);

        return new OkObjectResult("Aggregation received");
    }
}
