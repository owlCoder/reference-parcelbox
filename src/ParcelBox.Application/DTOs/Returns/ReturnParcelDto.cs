using ParcelBox.Domain.Common.Enums;

namespace ParcelBox.Application.DTOs.Returns;

public sealed class ReturnParcelDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public SizeCategory Size { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }
    public DateTimeOffset? StoredAt { get; set; }
    public DateTimeOffset? PickupDeadline { get; set; }

    public ReturnParcelDto()
    {
    }

    public ReturnParcelDto(Guid parcelId, string trackingCode, SizeCategory size, string? lockerCode, string? compartmentNumber, DateTimeOffset? storedAt, DateTimeOffset? pickupDeadline)
    {
        ParcelId = parcelId;
        TrackingCode = trackingCode;
        Size = size;
        LockerCode = lockerCode;
        CompartmentNumber = compartmentNumber;
        StoredAt = storedAt;
        PickupDeadline = pickupDeadline;
    }
}
