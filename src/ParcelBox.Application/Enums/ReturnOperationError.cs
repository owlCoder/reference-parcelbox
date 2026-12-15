namespace ParcelBox.Application.Enums;

public enum ReturnOperationError
{
    None = 0,
    TrackingCodeRequired = 1,
    ParcelNotFound = 2,
    ParcelNotAwaitingReturn = 3,
    CompartmentNotFound = 4,
    CompartmentStateConflict = 5,
    LockerJammed = 6,
    LockerUnavailable = 7,
    AlreadyCollected = 8,
    PersistenceUnavailable = 9
}
