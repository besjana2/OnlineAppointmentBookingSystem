using Termini.Domain;

namespace Termini.Application;

public sealed class BookingService(IAppointmentRepository appointments,
    IScheduleRepository schedule, IDoctorRepository doctors)
{
    public List<HistoryEntry> History(Actor actor) => appointments.History(actor.Username);

    public void Apply(Actor actor, string operation, long id, long from, long revision)
    {
        UseCaseException.Require(actor, operation);
        var user = actor.Username;
        bool changed = operation switch
        {
            "open" or "close" => schedule.SetAvailability(id, user, operation == "open"),
            "confirm" or "reject" => doctors.DoctorName(user) is string doctor &&
                appointments.Review(id, revision, user, doctor, operation),
            _ => appointments.Change(operation, id, from, user)
        };
        if (!changed)
            throw new UseCaseException(Failure.Conflict, "Orari ka ndryshuar. Zgjidh një termin tjetër.");
    }
}
