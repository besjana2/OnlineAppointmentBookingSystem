namespace Termini.Domain;

public enum Role { Patient, Doctor, Staff }

public sealed record Actor(string Username)
{
    public const string StaffAccount = "klinika";
    public Role Role => Username == StaffAccount ? Role.Staff :
        Username.StartsWith('@') ? Role.Doctor : Role.Patient;

    public bool Can(string operation) => Role switch
    {
        Role.Staff => operation is "toggle" or "open" or "close" or "addSlot"
            or "doctors" or "createDoctor" or "updateDoctor",
        Role.Doctor => operation is "confirm" or "reject" or "open" or "close",
        _ => operation is "book" or "move" or "cancel"
    };
}

public static class ClinicCalendar
{
    public static IEnumerable<DateTime> DefaultSlots(DateTime today)
    {
        for (var offset = 1; offset <= 14; offset++)
        {
            var day = today.Date.AddDays(offset);
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            foreach (int hour in new[] { 9, 10, 11, 13, 14, 15 })
                yield return day.AddHours(hour);
        }
    }

    public static bool CanSchedule(DateTime start, DateTime now, TimeZoneInfo zone) =>
        start > now && !zone.IsInvalidTime(start);
}
