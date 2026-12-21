using Termini.Domain;
namespace Termini.Application;

public sealed class BookingService(IAppointmentRepository repository,
    IScheduleRepository schedule, IDoctorRepository doctors)
{
    public static string Role(string user) => new Actor(user).Role.ToString().ToLowerInvariant();
    public bool Allowed(string user,string op) => new Actor(user).Can(op);

    public bool Apply(string user,string op,Input input) =>
        Allowed(user,op) && (op is "open" or "close"
            ? schedule.SetAvailability(input.Id,user,op=="open")
            : doctors.DoctorName(user) is string doctor
            ? repository.Review(input.Id,input.Revision,user,doctor,op)
            : repository.Change(op,input.Id,input.From,user));
}

public sealed record Input(string? Name,string? Pass,long Id=0,long From=0,long Revision=0,string? Display=null,string? Specialty=null,bool? Accepting=null,string? Doctor=null,string? Start=null);
