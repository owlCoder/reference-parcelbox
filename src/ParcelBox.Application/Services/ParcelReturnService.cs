using ParcelBox.Application.Common.Results;
using ParcelBox.Application.DTOs.Notifications;
using ParcelBox.Application.DTOs.Returns;
using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.Persistence;
using ParcelBox.Application.Interfaces.Policies;
using ParcelBox.Application.Interfaces.Repositories;
using ParcelBox.Application.Interfaces.Services;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Pickup.Enums;

namespace ParcelBox.Application.Services;

public sealed class ParcelReturnService : IParcelReturnService
{
    private static readonly ParcelStatus[] StoredStatus = [ParcelStatus.Stored];
    private static readonly ParcelStatus[] ReturnPendingStatus = [ParcelStatus.ReturnPending];

    private readonly IParcelRepository _parcels;
    private readonly IPickupAccessRepository _pickupAccesses;
    private readonly ILockerService _lockers;
    private readonly INotificationService _notifications;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IParcelReturnPolicy _policy;
    private readonly TimeProvider _timeProvider;

    public ParcelReturnService(IParcelRepository parcels, IPickupAccessRepository pickupAccesses, ILockerService lockers, INotificationService notifications, IUnitOfWork unitOfWork, IParcelReturnPolicy policy, TimeProvider timeProvider)
    {
        _parcels = parcels;
        _pickupAccesses = pickupAccesses;
        _lockers = lockers;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
        _policy = policy;
        _timeProvider = timeProvider;
    }

    public async Task<DeadlineProcessingResultDto> ProcessDeadlinesAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var result = new DeadlineProcessingResultDto();

        // Expire first, so a parcel whose deadline has already passed never receives a reminder.
        await ExpireOverdueParcelsAsync(now, result, cancellationToken);
        await SendRemindersAsync(now, result, cancellationToken);

        return result;
    }

    public async Task<IReadOnlyList<ReturnParcelDto>> GetAwaitingReturnAsync(CancellationToken cancellationToken)
    {
        var parcels = await _parcels.GetByStatusesAsync(ReturnPendingStatus, cancellationToken);

        return parcels
            .Select(parcel => new ReturnParcelDto(
                parcel.Id,
                parcel.TrackingCode,
                parcel.Size,
                parcel.LockerCode,
                parcel.CompartmentNumber,
                parcel.StoredAt,
                GetDeadline(parcel)))
            .ToList();
    }

    public async Task<Result<CollectReturnResultDto, ReturnOperationError>> CollectForReturnAsync(string trackingCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(trackingCode))
        {
            return CollectFailure(ReturnOperationError.TrackingCodeRequired);
        }

        var parcel = await _parcels.GetByTrackingCodeAsync(trackingCode.Trim(), cancellationToken);

        if (parcel.Id == Guid.Empty)
        {
            return CollectFailure(ReturnOperationError.ParcelNotFound);
        }

        if (parcel.Status == ParcelStatus.ReturnedToSender)
        {
            return CollectFailure(ReturnOperationError.AlreadyCollected);
        }

        if (parcel.Status != ParcelStatus.ReturnPending)
        {
            return CollectFailure(ReturnOperationError.ParcelNotAwaitingReturn);
        }

        // Nothing is changed before the compartment opens. If the controller fails, the parcel stays
        // ReturnPending and the courier can try again; the compartment is never released unconfirmed.
        var opened = await _lockers.OpenForPickupAsync(parcel.Id, cancellationToken);

        if (opened.IsFailure)
        {
            return CollectFailure(MapLockerError(opened.Error));
        }

        var compartment = opened.Value;
        var now = _timeProvider.GetUtcNow();
        var failure = ReturnOperationError.None;

        var committed = await _unitOfWork.TryExecuteInTransactionAsync(async transactionToken =>
        {
            // The conditional status change lets only one courier complete the same return.
            var claim = await _parcels.TryCompleteReturnAsync(parcel.Id, transactionToken);

            if (claim != ClaimResult.Claimed)
            {
                failure = claim == ClaimResult.Conflict
                    ? ReturnOperationError.AlreadyCollected
                    : ReturnOperationError.PersistenceUnavailable;
                return false;
            }

            var release = _lockers.Release(compartment, parcel.Id);

            if (release.IsFailure)
            {
                failure = ReturnOperationError.CompartmentStateConflict;
                return false;
            }

            parcel.Status = ParcelStatus.ReturnedToSender;
            parcel.ReturnedAt = now;
            return true;
        }, cancellationToken);

        if (!committed)
        {
            return CollectFailure(failure == ReturnOperationError.None
                ? ReturnOperationError.PersistenceUnavailable
                : failure);
        }

        return Result<CollectReturnResultDto, ReturnOperationError>.Success(
            new CollectReturnResultDto(
                parcel.TrackingCode,
                parcel.Status,
                parcel.LockerCode,
                parcel.CompartmentNumber,
                now));
    }

    private async Task ExpireOverdueParcelsAsync(DateTimeOffset now, DeadlineProcessingResultDto result, CancellationToken cancellationToken)
    {
        var stored = await _parcels.GetByStatusesAsync(StoredStatus, cancellationToken);

        foreach (var candidate in stored.Where(parcel => IsOverdue(parcel, now)))
        {
            var parcel = await _parcels.GetByIdAsync(candidate.Id, cancellationToken);

            if (parcel.Status != ParcelStatus.Stored)
            {
                continue;
            }

            var access = await _pickupAccesses.GetByParcelIdAsync(parcel.Id, cancellationToken);

            var committed = await _unitOfWork.TryExecuteInTransactionAsync(async transactionToken =>
            {
                // Conditional change: a parcel that is being picked up right now is not expired.
                var claim = await _parcels.TryBeginReturnAsync(parcel.Id, transactionToken);

                if (claim != ClaimResult.Claimed)
                {
                    return false;
                }

                parcel.Status = ParcelStatus.ReturnPending;

                // The recipient's code stops working; a new code cannot be reissued either,
                // because reissue requires a Stored parcel.
                if (access.Id != Guid.Empty && access.Status != PickupStatus.Used)
                {
                    access.Status = PickupStatus.Revoked;
                }

                return true;
            }, cancellationToken);

            if (!committed)
            {
                continue;
            }

            result.ParcelsExpired++;

            // Sent only after commit; a failed notice does not undo the expiry.
            var notice = new ParcelNoticeDto(parcel.RecipientPhone, parcel.TrackingCode, GetDeadline(parcel) ?? now);
            var delivery = await _notifications.SendReturnNoticeAsync(notice, cancellationToken);

            if (delivery == PickupMessageStatus.Failed)
            {
                result.ExpiryNoticesFailed++;
            }
        }
    }

    private async Task SendRemindersAsync(DateTimeOffset now, DeadlineProcessingResultDto result, CancellationToken cancellationToken)
    {
        var stored = await _parcels.GetByStatusesAsync(StoredStatus, cancellationToken);

        foreach (var candidate in stored.Where(parcel => IsDueForReminder(parcel, now)))
        {
            var parcel = await _parcels.GetByIdAsync(candidate.Id, cancellationToken);

            if (parcel.Status != ParcelStatus.Stored || parcel.ReminderSentAt is not null)
            {
                continue;
            }

            var notice = new ParcelNoticeDto(parcel.RecipientPhone, parcel.TrackingCode, GetDeadline(parcel) ?? now);
            var delivery = await _notifications.SendPickupReminderAsync(notice, cancellationToken);

            if (delivery == PickupMessageStatus.Failed)
            {
                // Not recorded, so the reminder is attempted again on the next run.
                result.RemindersFailed++;
                continue;
            }

            parcel.ReminderSentAt = now;
            await _unitOfWork.TrySaveChangesAsync(cancellationToken);
            result.RemindersSent++;
        }
    }

    private bool IsOverdue(Parcel parcel, DateTimeOffset now)
    {
        var deadline = GetDeadline(parcel);
        return deadline is not null && now >= deadline;
    }

    private bool IsDueForReminder(Parcel parcel, DateTimeOffset now)
    {
        var deadline = GetDeadline(parcel);

        return parcel.ReminderSentAt is null &&
            deadline is not null &&
            now < deadline &&
            deadline - now <= _policy.ReminderLeadTime;
    }

    private DateTimeOffset? GetDeadline(Parcel parcel)
    {
        // Parcels stored before deadlines were introduced fall back to the configured pickup period.
        return parcel.PickupDeadline ?? parcel.StoredAt?.Add(_policy.PickupPeriod);
    }

    private static ReturnOperationError MapLockerError(LockerOperationError error)
    {
        return error switch
        {
            LockerOperationError.CompartmentNotFound => ReturnOperationError.CompartmentNotFound,
            LockerOperationError.Jammed => ReturnOperationError.LockerJammed,
            LockerOperationError.Unavailable => ReturnOperationError.LockerUnavailable,
            _ => ReturnOperationError.CompartmentStateConflict
        };
    }

    private static Result<CollectReturnResultDto, ReturnOperationError> CollectFailure(ReturnOperationError error)
    {
        return Result<CollectReturnResultDto, ReturnOperationError>.Failure(error);
    }
}
