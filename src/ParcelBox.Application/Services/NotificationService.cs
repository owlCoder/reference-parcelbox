using System.Globalization;
using ParcelBox.Application.DTOs.External;
using ParcelBox.Application.DTOs.Notifications;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.External;
using ParcelBox.Application.Interfaces.Services;

namespace ParcelBox.Application.Services;

public sealed class NotificationService : INotificationService
{
    private readonly IMessageGateway _messageGateway;

    public NotificationService(IMessageGateway messageGateway)
    {
        _messageGateway = messageGateway;
    }

    public async Task<PickupMessageStatus> SendPickupCodeAsync(PickupNotificationDto notification, CancellationToken cancellationToken)
    {
        var message = new OutboundMessageDto(
            notification.RecipientPhone,
            $"Parcel {notification.TrackingCode} is ready. Pickup code: {notification.PickupCode}");

        return await SendAsync(message, cancellationToken);
    }

    public Task<PickupMessageStatus> SendPickupReminderAsync(ParcelNoticeDto notice, CancellationToken cancellationToken)
    {
        var message = new OutboundMessageDto(
            notice.RecipientPhone,
            $"Reminder: parcel {notice.TrackingCode} is waiting for you. Pick it up before {FormatDeadline(notice.PickupDeadline)} or it will be returned to the sender.");

        return SendAsync(message, cancellationToken);
    }

    public Task<PickupMessageStatus> SendReturnNoticeAsync(ParcelNoticeDto notice, CancellationToken cancellationToken)
    {
        var message = new OutboundMessageDto(
            notice.RecipientPhone,
            $"Parcel {notice.TrackingCode} was not picked up by {FormatDeadline(notice.PickupDeadline)} and will be returned to the sender. Your pickup code is no longer valid.");

        return SendAsync(message, cancellationToken);
    }

    private async Task<PickupMessageStatus> SendAsync(OutboundMessageDto message, CancellationToken cancellationToken)
    {
        var result = await _messageGateway.SendAsync(message, cancellationToken);

        return result.IsSuccess
            ? PickupMessageStatus.Delivered
            : PickupMessageStatus.Failed;
    }

    private static string FormatDeadline(DateTimeOffset deadline)
    {
        return deadline.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
    }
}
