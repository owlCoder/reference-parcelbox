using ParcelBox.Application.Enums;
using ParcelBox.Application.Interfaces.Services;
using ParcelBox.Application.Policies;
using ParcelBox.Application.Services;
using ParcelBox.Application.Services.CompartmentSelection;
using ParcelBox.Application.Tests.TestDoubles;
using ParcelBox.Domain.Common.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;
using ParcelBox.Domain.Parcels.Enums;
using ParcelBox.Domain.Parcels.Models;
using ParcelBox.Domain.Pickup.Enums;
using ParcelBox.Domain.Pickup.Models;

namespace ParcelBox.Application.Tests.Services;

public sealed class ParcelReturnServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-10T10:00:00+00:00");

    private readonly ParcelRepositoryFake _parcels = new();
    private readonly CompartmentRepositoryFake _compartments = new();
    private readonly PickupAccessRepositoryFake _pickupAccesses = new();
    private readonly MessageGatewayFake _messageGateway = new();
    private readonly LockerControllerFake _lockerController = new();
    private readonly UnitOfWorkFake _unitOfWork = new();
    private readonly ParcelReturnPolicy _policy = new();

    [Fact]
    public async Task ProcessDeadlinesAsync_ExpiresOverdueParcel_RevokesAccessAndSendsNotice()
    {
        var parcel = AddStoredParcel("PB-OVERDUE", Now.AddHours(-1));
        var access = AddPickupAccess(parcel.Id);

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, result.ParcelsExpired);
        Assert.Equal(0, result.ExpiryNoticesFailed);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
        Assert.Equal(PickupStatus.Revoked, access.Status);
        Assert.Contains("will be returned to the sender", _messageGateway.LastMessage?.Text);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_ExpiresParcel_ExactlyAtDeadline()
    {
        var parcel = AddStoredParcel("PB-BOUNDARY", Now);

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, result.ParcelsExpired);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_LeavesParcelStored_BeforeDeadlineAndReminderWindow()
    {
        var parcel = AddStoredParcel("PB-EARLY", Now.AddDays(3));
        var access = AddPickupAccess(parcel.Id);

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(0, result.ParcelsExpired);
        Assert.Equal(0, result.RemindersSent);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Equal(PickupStatus.Active, access.Status);
        Assert.Empty(_messageGateway.Messages);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_IsSafeToRunRepeatedly()
    {
        AddStoredParcel("PB-OVERDUE", Now.AddHours(-1));
        var service = CreateService();

        var first = await service.ProcessDeadlinesAsync(CancellationToken.None);
        var second = await service.ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, first.ParcelsExpired);
        Assert.Equal(0, second.ParcelsExpired);
        Assert.Single(_messageGateway.Messages);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_KeepsExpiry_WhenReturnNoticeCannotBeSent()
    {
        var parcel = AddStoredParcel("PB-OVERDUE", Now.AddHours(-1));
        _messageGateway.Error = MessageGatewayError.Unavailable;

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, result.ParcelsExpired);
        Assert.Equal(1, result.ExpiryNoticesFailed);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_DoesNotExpireParcel_WhilePickupIsPending()
    {
        var parcel = AddStoredParcel("PB-PICKUP", Now.AddHours(-1));
        parcel.Status = ParcelStatus.PickupPending;

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(0, result.ParcelsExpired);
        Assert.Equal(ParcelStatus.PickupPending, parcel.Status);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_UsesStoredAt_ForParcelWithoutDeadline()
    {
        var parcel = AddStoredParcel("PB-LEGACY", null);
        parcel.StoredAt = Now - _policy.PickupPeriod - TimeSpan.FromMinutes(1);

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, result.ParcelsExpired);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_SendsReminderOnce_WhenDeadlineIsNear()
    {
        var parcel = AddStoredParcel("PB-SOON", Now.AddHours(5));
        var service = CreateService();

        var first = await service.ProcessDeadlinesAsync(CancellationToken.None);
        var second = await service.ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, first.RemindersSent);
        Assert.Equal(0, second.RemindersSent);
        Assert.Equal(Now, parcel.ReminderSentAt);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        var message = Assert.Single(_messageGateway.Messages);
        Assert.Contains("Reminder", message.Text);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_RetriesReminder_WhenMessageGatewayWasUnavailable()
    {
        var parcel = AddStoredParcel("PB-SOON", Now.AddHours(5));
        var service = CreateService();
        _messageGateway.Error = MessageGatewayError.Unavailable;

        var failed = await service.ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, failed.RemindersFailed);
        Assert.Null(parcel.ReminderSentAt);

        _messageGateway.Error = MessageGatewayError.None;
        var retried = await service.ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(1, retried.RemindersSent);
        Assert.Equal(Now, parcel.ReminderSentAt);
    }

    [Fact]
    public async Task ProcessDeadlinesAsync_DoesNotRemind_OverdueParcel()
    {
        AddStoredParcel("PB-OVERDUE", Now.AddHours(-1));

        var result = await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        Assert.Equal(0, result.RemindersSent);
        Assert.DoesNotContain(_messageGateway.Messages, message => message.Text.Contains("Reminder", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetAwaitingReturnAsync_ListsOnlyParcelsAwaitingReturn()
    {
        var awaiting = AddStoredParcel("PB-RETURN", Now.AddHours(-1));
        awaiting.Status = ParcelStatus.ReturnPending;
        AddStoredParcel("PB-STORED", Now.AddDays(2));

        var parcels = await CreateService().GetAwaitingReturnAsync(CancellationToken.None);

        var item = Assert.Single(parcels);
        Assert.Equal("PB-RETURN", item.TrackingCode);
        Assert.Equal(Now.AddHours(-1), item.PickupDeadline);
    }

    [Fact]
    public async Task CollectForReturnAsync_ReturnsParcelAndReleasesCompartment()
    {
        var parcel = AddStoredParcel("PB-RETURN", Now.AddHours(-1));
        parcel.Status = ParcelStatus.ReturnPending;
        var compartment = AddCompartment(parcel.Id);

        var result = await CreateService().CollectForReturnAsync("PB-RETURN", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(ParcelStatus.ReturnedToSender, result.Value.ParcelStatus);
        Assert.Equal(ParcelStatus.ReturnedToSender, parcel.Status);
        Assert.Equal(Now, parcel.ReturnedAt);
        Assert.Equal(CompartmentStatus.Available, compartment.Status);
        Assert.Null(compartment.ParcelId);
        Assert.Equal(1, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CollectForReturnAsync_LeavesStateUnchanged_WhenLockerIsJammed()
    {
        var parcel = AddStoredParcel("PB-RETURN", Now.AddHours(-1));
        parcel.Status = ParcelStatus.ReturnPending;
        var compartment = AddCompartment(parcel.Id);
        _lockerController.Error = LockerControllerError.Jammed;

        var result = await CreateService().CollectForReturnAsync("PB-RETURN", CancellationToken.None);

        Assert.Equal(ReturnOperationError.LockerJammed, result.Error);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
        Assert.Equal(CompartmentStatus.Occupied, compartment.Status);
        Assert.Equal(parcel.Id, compartment.ParcelId);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task CollectForReturnAsync_RejectsParcelThatIsStillStored()
    {
        var parcel = AddStoredParcel("PB-STORED", Now.AddDays(2));
        var compartment = AddCompartment(parcel.Id);

        var result = await CreateService().CollectForReturnAsync("PB-STORED", CancellationToken.None);

        Assert.Equal(ReturnOperationError.ParcelNotAwaitingReturn, result.Error);
        Assert.Equal(ParcelStatus.Stored, parcel.Status);
        Assert.Equal(CompartmentStatus.Occupied, compartment.Status);
    }

    [Fact]
    public async Task CollectForReturnAsync_RejectsParcelThatWasAlreadyReturned()
    {
        var parcel = AddStoredParcel("PB-RETURNED", Now.AddDays(-1));
        parcel.Status = ParcelStatus.ReturnedToSender;

        var result = await CreateService().CollectForReturnAsync("PB-RETURNED", CancellationToken.None);

        Assert.Equal(ReturnOperationError.AlreadyCollected, result.Error);
    }

    [Fact]
    public async Task CollectForReturnAsync_RejectsUnknownAndMissingTrackingCode()
    {
        var service = CreateService();

        var unknown = await service.CollectForReturnAsync("PB-UNKNOWN", CancellationToken.None);
        var missing = await service.CollectForReturnAsync(" ", CancellationToken.None);

        Assert.Equal(ReturnOperationError.ParcelNotFound, unknown.Error);
        Assert.Equal(ReturnOperationError.TrackingCodeRequired, missing.Error);
    }

    [Fact]
    public async Task CollectForReturnAsync_ReportsPersistenceFailure_WhenSaveFails()
    {
        var parcel = AddStoredParcel("PB-RETURN", Now.AddHours(-1));
        parcel.Status = ParcelStatus.ReturnPending;
        AddCompartment(parcel.Id);
        _unitOfWork.CanSave = false;

        var result = await CreateService().CollectForReturnAsync("PB-RETURN", CancellationToken.None);

        Assert.Equal(ReturnOperationError.PersistenceUnavailable, result.Error);
    }

    [Fact]
    public async Task PickupAndReissue_AreRejected_AfterParcelExpired()
    {
        var parcel = AddStoredParcel("PB-OVERDUE", Now.AddHours(-1));
        AddPickupAccess(parcel.Id);
        AddCompartment(parcel.Id);
        await CreateService().ProcessDeadlinesAsync(CancellationToken.None);

        var pickupAccessService = new PickupAccessService(_pickupAccesses, new PickupCodeServiceFake());
        var pickupService = new PickupService(_parcels, CreateLockerService(), pickupAccessService, _unitOfWork, new FixedTimeProvider(Now));
        var reissueService = new PickupCodeReissueService(_parcels, pickupAccessService, new NotificationService(_messageGateway), _unitOfWork, new FixedTimeProvider(Now));

        var pickup = await pickupService.CompletePickupAsync("PB-OVERDUE", "123456", CancellationToken.None);
        var reissue = await reissueService.ReissueAsync("PB-OVERDUE", CancellationToken.None);

        Assert.Equal(PickupOperationError.ParcelAwaitingReturn, pickup.Error);
        Assert.Equal(PickupOperationError.ParcelAwaitingReturn, reissue.Error);
        Assert.Equal(ParcelStatus.ReturnPending, parcel.Status);
    }

    private ParcelReturnService CreateService()
    {
        return new ParcelReturnService(
            _parcels,
            _pickupAccesses,
            CreateLockerService(),
            new NotificationService(_messageGateway),
            _unitOfWork,
            _policy,
            new FixedTimeProvider(Now));
    }

    private LockerService CreateLockerService()
    {
        ICompartmentSelectionStrategy[] strategies =
        [
            new CompactCompartmentSelectionStrategy(),
            new PreserveLargeCompartmentSelectionStrategy(),
            new BalancedCompartmentSelectionStrategy()
        ];

        return new LockerService(_compartments, _lockerController, strategies);
    }

    private Parcel AddStoredParcel(string trackingCode, DateTimeOffset? pickupDeadline)
    {
        var parcel = new Parcel
        {
            Id = Guid.NewGuid(),
            TrackingCode = trackingCode,
            RecipientPhone = "+38160111222",
            Size = SizeCategory.Small,
            Status = ParcelStatus.Stored,
            LockerCode = "PB-01",
            CompartmentNumber = $"A{_parcels.Items.Count + 1}",
            CreatedAt = Now.AddDays(-6),
            StoredAt = pickupDeadline?.Subtract(_policy.PickupPeriod),
            PickupDeadline = pickupDeadline
        };

        _parcels.Items.Add(parcel);
        return parcel;
    }

    private PickupAccess AddPickupAccess(Guid parcelId)
    {
        var access = new PickupAccess
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            CodeHash = "hash:123456",
            ExpiresAt = Now.AddHours(24),
            Status = PickupStatus.Active
        };

        _pickupAccesses.Items.Add(access);
        return access;
    }

    private Compartment AddCompartment(Guid parcelId)
    {
        var compartment = new Compartment
        {
            Id = Guid.NewGuid(),
            LockerCode = "PB-01",
            Number = $"A{_compartments.Items.Count + 1}",
            Size = SizeCategory.Small,
            Status = CompartmentStatus.Occupied,
            ParcelId = parcelId
        };

        _compartments.Items.Add(compartment);
        return compartment;
    }
}
