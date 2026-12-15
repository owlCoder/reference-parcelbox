using ParcelBox.Application.DTOs.Notifications;
using ParcelBox.Application.Enums;

namespace ParcelBox.Application.Interfaces.Services;

public interface INotificationService
{
    Task<PickupMessageStatus> SendPickupCodeAsync(PickupNotificationDto notification, CancellationToken cancellationToken);

    Task<PickupMessageStatus> SendPickupReminderAsync(ParcelNoticeDto notice, CancellationToken cancellationToken);

    Task<PickupMessageStatus> SendReturnNoticeAsync(ParcelNoticeDto notice, CancellationToken cancellationToken);
}
