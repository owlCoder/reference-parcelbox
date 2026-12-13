using ParcelBox.Application.Enums;

namespace ParcelBox.Api.Extensions;

internal static class ReturnErrorHttpExtensions
{
    public static IResult ToProblemResult(this ReturnOperationError error)
    {
        return error switch
        {
            ReturnOperationError.TrackingCodeRequired => ProblemResults.Create(error, 400, "Tracking code is required."),
            ReturnOperationError.ParcelNotFound => ProblemResults.Create(error, 404, "Parcel was not found."),
            ReturnOperationError.ParcelNotAwaitingReturn => ProblemResults.Create(error, 409, "Parcel is not awaiting return to the sender."),
            ReturnOperationError.CompartmentNotFound => ProblemResults.Create(error, 404, "Compartment was not found."),
            ReturnOperationError.CompartmentStateConflict => ProblemResults.Create(error, 409, "Compartment state changed during collection."),
            ReturnOperationError.LockerJammed => ProblemResults.Create(error, 503, "Locker compartment is jammed. The parcel is still awaiting return."),
            ReturnOperationError.LockerUnavailable => ProblemResults.Create(error, 503, "Locker controller is unavailable. The parcel is still awaiting return."),
            ReturnOperationError.AlreadyCollected => ProblemResults.Create(error, 409, "Parcel has already been returned to the sender."),
            ReturnOperationError.PersistenceUnavailable => ProblemResults.Create(error, 503, "Database operation failed. Try again later."),
            _ => ProblemResults.Create(error, 500, "The operation could not be completed.")
        };
    }
}
