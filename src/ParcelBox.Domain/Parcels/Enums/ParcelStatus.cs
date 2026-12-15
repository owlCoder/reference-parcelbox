namespace ParcelBox.Domain.Parcels.Enums;

public enum ParcelStatus
{
    Registered = 1,
    Stored = 2,
    PickedUp = 3,
    StoragePending = 4,
    PickupPending = 5,
    ReturnPending = 6,
    ReturnedToSender = 7
}
