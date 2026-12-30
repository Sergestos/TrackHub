using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using TrackHub.Domain.Entities;
using TrackHub.Messaging.Aggregations;

namespace TrackHub.Service.Aggregation.Transport;

public sealed class AggregationFunctionClient : IAggregationRequestService
{
    private readonly HttpClient _httpClient;

    private readonly ILogger<AggregationFunctionClient> _logger;

    public AggregationFunctionClient(HttpClient httpClient, ILogger<AggregationFunctionClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }    

    public Task SendAggregationRequestOnCreate(Record[] records, DateTime playDate, string userId)
    {
        var aggregationMessage = new AggregationEventMessage()
        {
            EventDate = DateTime.UtcNow,
            PlayDate = playDate,
            UserId = userId,
            NewRecords = ToAggregation(records),
            OldRecords = null,
        };

        return SendAggregationAsync(aggregationMessage);
    }

    public Task SendAggregationRequestOnUpdate(Record[] newRecords, Record[] oldRecords, string userId, DateTime playDate)
    {

        var aggregationMessage = new AggregationEventMessage()
        {
            EventDate = DateTime.UtcNow,
            PlayDate = playDate,
            UserId = userId,
            NewRecords = ToAggregation(newRecords),
            OldRecords = ToAggregation(oldRecords)
        };

        return SendAggregationAsync(aggregationMessage);
    }

    public Task SendAggregationRequestOnDelete(Record[] oldRecords, string userId, DateTime playDate)
    {
        var aggregationMessage = new AggregationEventMessage()
        {
            EventDate = DateTime.UtcNow,
            PlayDate = playDate,
            UserId = userId,
            NewRecords = null,
            OldRecords = ToAggregation(oldRecords)
        };

        return SendAggregationAsync(aggregationMessage);
    }

    private async Task SendAggregationAsync(AggregationEventMessage payload)
    {
        var requestId = Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/aggregation")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("X-Aggregation-Id", requestId);

        // The exercise is already saved and replaying a delta can double-count it.
        try
        {
            using var response = await _httpClient.SendAsync(request, CancellationToken.None);
            if (!response.IsSuccessStatusCode)
                _logger.LogError("Aggregation {AggregationRequestId} returned HTTP {StatusCode} for user {UserId} on {PlayDate}",
                    requestId, (int)response.StatusCode, payload.UserId, payload.PlayDate);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _logger.LogError(ex, "Aggregation request {AggregationRequestId} failed for user {UserId} on {PlayDate}",
                requestId, payload.UserId, payload.PlayDate);
        }
    }

   private AggregationRecord ToAggregation(Record record) => new()
    {
        PlayDuration = record.PlayDuration,
        Author = record.Author,
        Name = record.Name,
        RecordType = record.RecordType,
        PlayType = record.PlayType,
    };

    private AggregationRecord[] ToAggregation(Record[] records) =>
        Array.ConvertAll(records, ToAggregation);
}
