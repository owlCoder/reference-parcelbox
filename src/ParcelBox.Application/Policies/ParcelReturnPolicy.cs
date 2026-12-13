using ParcelBox.Application.Interfaces.Policies;

namespace ParcelBox.Application.Policies;

public sealed class ParcelReturnPolicy : IParcelReturnPolicy
{
    public static readonly TimeSpan DefaultPickupPeriod = TimeSpan.FromDays(5);
    public static readonly TimeSpan DefaultReminderLeadTime = TimeSpan.FromHours(24);

    public TimeSpan PickupPeriod { get; set; } = DefaultPickupPeriod;
    public TimeSpan ReminderLeadTime { get; set; } = DefaultReminderLeadTime;
}
