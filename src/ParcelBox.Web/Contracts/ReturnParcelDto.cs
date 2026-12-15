using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class ReturnParcelDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public SizeCategory Size { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }
    public DateTimeOffset? StoredAt { get; set; }
    public DateTimeOffset? PickupDeadline { get; set; }
}
