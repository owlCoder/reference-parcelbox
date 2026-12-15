namespace ParcelBox.Application.Interfaces.Policies;

public interface IParcelReturnPolicy
{
    TimeSpan PickupPeriod { get; }

    TimeSpan ReminderLeadTime { get; }
}
