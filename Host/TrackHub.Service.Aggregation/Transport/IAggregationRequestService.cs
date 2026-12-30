using TrackHub.Domain.Entities;

namespace TrackHub.Service.Aggregation.Transport;

public interface IAggregationRequestService
{    
    Task SendAggregationRequestOnCreate(Record[] records, DateTime playDate, string userId);

    Task SendAggregationRequestOnUpdate(Record[] newRecords, Record[] oldRecords, string userId, DateTime playDate);

    Task SendAggregationRequestOnDelete(Record[] oldRecords, string userId, DateTime playDate);
}
