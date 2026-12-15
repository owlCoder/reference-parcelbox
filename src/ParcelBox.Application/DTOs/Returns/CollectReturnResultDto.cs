using ParcelBox.Domain.Parcels.Enums;

namespace ParcelBox.Application.DTOs.Returns;

public sealed class CollectReturnResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }
    public DateTimeOffset ReturnedAt { get; set; }

    public CollectReturnResultDto()
    {
    }

    public CollectReturnResultDto(string trackingCode, ParcelStatus parcelStatus, string? lockerCode, string? compartmentNumber, DateTimeOffset returnedAt)
    {
        TrackingCode = trackingCode;
        ParcelStatus = parcelStatus;
        LockerCode = lockerCode;
        CompartmentNumber = compartmentNumber;
        ReturnedAt = returnedAt;
    }
}
