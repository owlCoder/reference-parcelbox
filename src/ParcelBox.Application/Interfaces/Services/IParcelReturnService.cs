using ParcelBox.Application.Common.Results;
using ParcelBox.Application.DTOs.Returns;
using ParcelBox.Application.Enums;

namespace ParcelBox.Application.Interfaces.Services;

public interface IParcelReturnService
{
    Task<DeadlineProcessingResultDto> ProcessDeadlinesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ReturnParcelDto>> GetAwaitingReturnAsync(CancellationToken cancellationToken);

    Task<Result<CollectReturnResultDto, ReturnOperationError>> CollectForReturnAsync(string trackingCode, CancellationToken cancellationToken);
}
