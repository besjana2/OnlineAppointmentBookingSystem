using Termini.Domain;

namespace Termini.Application;

public sealed record CalendarView(string User, string Role, List<SlotView> Slots);

public sealed class ScheduleService(IScheduleRepository schedule, IDoctorRepository doctors, TimeProvider clock)
{
    public CalendarView List(Actor actor)
    {
        var doctor = doctors.DoctorName(actor.Username);
        if (actor.Role == Role.Doctor && doctor == null)
            throw new UseCaseException(Failure.Forbidden, "Profili i mjekut nuk ekziston.");
        return new CalendarView(actor.Username, actor.Role.ToString().ToLowerInvariant(),
            schedule.List(actor.Username, actor.Role == Role.Staff, doctor));
    }

    public void Add(Actor actor, string? doctor, string? time)
    {
        UseCaseException.Require(actor, "addSlot");
        if (!DateTime.TryParseExact(time, "yyyy-MM-dd HH:mm",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var start)
            || !ClinicCalendar.CanSchedule(start, clock.GetLocalNow().DateTime, clock.LocalTimeZone))
            throw new UseCaseException(Failure.Invalid, "Zgjidh një datë dhe orë të vlefshme në të ardhmen.");
        if (!schedule.AddSlot(doctor ?? "", time!, actor.Username))
            throw new UseCaseException(Failure.Conflict, "Orari ekziston ose mjeku nuk pranon rezervime të reja.");
    }
}
