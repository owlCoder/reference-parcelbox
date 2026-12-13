using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class CollectReturnResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }
    public DateTimeOffset ReturnedAt { get; set; }
}
