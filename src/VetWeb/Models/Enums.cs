namespace VetWeb.Models;

/// <summary>
/// Represents the lifecycle state of a clinic appointment.
/// </summary>
public enum AppointmentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Completed = 3,
    Cancelled = 4
}

/// <summary>
/// Bitmask of clinic working days.
/// </summary>
[Flags]
public enum WorkingDaysMask
{
    None = 0,
    Monday = 1 << 0,
    Tuesday = 1 << 1,
    Wednesday = 1 << 2,
    Thursday = 1 << 3,
    Friday = 1 << 4,
    Saturday = 1 << 5,
    Sunday = 1 << 6,
    Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,
    MondayToSaturday = Weekdays | Saturday,
    AllDays = MondayToSaturday | Sunday
}
