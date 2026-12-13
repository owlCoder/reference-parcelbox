namespace ParcelBox.Application.DTOs.Notifications;

public sealed class ParcelNoticeDto
{
    public string RecipientPhone { get; set; } = string.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public DateTimeOffset PickupDeadline { get; set; }

    public ParcelNoticeDto()
    {
    }

    public ParcelNoticeDto(string recipientPhone, string trackingCode, DateTimeOffset pickupDeadline)
    {
        RecipientPhone = recipientPhone;
        TrackingCode = trackingCode;
        PickupDeadline = pickupDeadline;
    }
}
