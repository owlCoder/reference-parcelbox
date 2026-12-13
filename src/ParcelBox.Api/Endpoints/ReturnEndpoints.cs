using ParcelBox.Api.Extensions;
using ParcelBox.Application.Interfaces.Services;

namespace ParcelBox.Api.Endpoints;

public static class ReturnEndpoints
{
    public static IEndpointRouteBuilder MapReturnEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/returns")
            .WithTags("Returns");

        group.MapPost("/process-deadlines", ProcessDeadlinesAsync);
        group.MapGet("/pending", GetAwaitingReturnAsync);
        group.MapPost("/{trackingCode}/collect", CollectForReturnAsync);

        return endpoints;
    }

    private static async Task<IResult> ProcessDeadlinesAsync(IParcelReturnService service, CancellationToken cancellationToken)
    {
        var result = await service.ProcessDeadlinesAsync(cancellationToken);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetAwaitingReturnAsync(IParcelReturnService service, CancellationToken cancellationToken)
    {
        var parcels = await service.GetAwaitingReturnAsync(cancellationToken);
        return Results.Ok(parcels);
    }

    private static async Task<IResult> CollectForReturnAsync(string trackingCode, IParcelReturnService service, CancellationToken cancellationToken)
    {
        var result = await service.CollectForReturnAsync(trackingCode, cancellationToken);

        return result.IsFailure
            ? result.Error.ToProblemResult()
            : Results.Ok(result.Value);
    }
}
